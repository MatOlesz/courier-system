using CourierSystem.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SenderService.Data;
using SenderService.Models;
using SenderService.Services;

namespace SenderService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShipmentsController : ControllerBase
{
    private readonly SenderDbContext _db;
    private readonly KafkaProducerService _kafka;

    public ShipmentsController(SenderDbContext db, KafkaProducerService kafka)
    {
        _db = db;
        _kafka = kafka;
    }

    public record CreateShipmentRequest(string RecipientName, string RecipientAddress);

    //POST /api/shipments - rejestracja nowej przesyłki oraz publikacja zdarzenia w Kafce
    [HttpPost]
    public async Task<IActionResult> CreateShipment([FromBody] CreateShipmentRequest request)
    {
        var trackingNumber = $"PKG-{Guid.NewGuid().ToString()[..8].ToUpper()}";

        var shipment = new Shipment
        {
            TrackingNumber = trackingNumber,
            RecipientName = request.RecipientName,
            RecipientAddress = request.RecipientAddress,
            Status = "Created",
            CreatedAt = DateTime.UtcNow
        };

        //1. Zapisanie paczki w lokalnej bazie sender_db
        _db.Shipments.Add(shipment);
        await _db.SaveChangesAsync();

        //Tworzenie zdarzenia z unikalnym EventId i wysyłanie jej do Kafki
        var shipmentEvent = new ShipmentEvent
        {
            EventId = Guid.NewGuid(),
            EventType = EventTypes.ShipmentCreated,
            TrackingNumber = shipment.TrackingNumber,
            OccurredAt = shipment.CreatedAt,
            RecipientName = shipment.RecipientName,
            RecipientAddress = shipment.RecipientAddress
        };

        await _kafka.PublishEventAsync(shipmentEvent);

        return CreatedAtAction(nameof(GetAll), new { id = shipment.Id }, shipment);
    }
    // GET /api/shipments - pobranie wszystkich przesyłek z lokalnej bazy sender_db
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var shipments = await _db.Shipments
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

        return Ok(shipments);
    }
}