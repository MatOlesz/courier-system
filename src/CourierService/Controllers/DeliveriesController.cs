using CourierService.Data;
using CourierService.Services;
using CourierSystem.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourierService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DeliveriesController : ControllerBase
{
    private readonly CourierDbContext _db;
    private readonly KafkaProducerService _kafka;

    public DeliveriesController(CourierDbContext db, KafkaProducerService kafka)
    {
        _db = db;
        _kafka = kafka;
    }

    //GET /api/deliveries - lista wszystkich paczek w systemie kuriera
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var deliveries = await _db.Deliveries
            .OrderByDescending(d => d.UpdatedAt)
            .ToListAsync();

        return Ok(deliveries);
    }

    //POST /api/deliveries/{trackingNumber}/pickup - kurier odbiera paczkę od nadawcy
    [HttpPost("{trackingNumber}/pickup")]
    public async Task<IActionResult> Pickup(string trackingNumber)
    {
        var delivery = await _db.Deliveries
            .FirstOrDefaultAsync(d => d.TrackingNumber == trackingNumber);

        if (delivery is null)
            return NotFound(new { Message = "Nie znaleziono paczki." });

        if (delivery.Status != "ReadyForPickup")
            return BadRequest(new { Message = $"Nie można odebrać paczki w statusie: {delivery.Status}" });

        delivery.Status = "PickedUp";
        delivery.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _kafka.PublishEventAsync(new ShipmentEvent
        {
            EventId = Guid.NewGuid(),
            EventType = EventTypes.ShipmentPickedUp,
            TrackingNumber = delivery.TrackingNumber,
            OccurredAt = delivery.UpdatedAt,
            Details = "Przesyłka odebrana przez kuriera"
        });

        return Ok(delivery);
    }

    //POST /api/deliveries/{trackingNumber}/deliver - kurier doręcza paczkę odbiorcy
    [HttpPost("{trackingNumber}/deliver")]
    public async Task<IActionResult> Deliver(string trackingNumber)
    {
        var delivery = await _db.Deliveries
            .FirstOrDefaultAsync(d => d.TrackingNumber == trackingNumber);

        if (delivery is null)
            return NotFound(new { Message = "Nie znaleziono paczki." });

        if (delivery.Status != "PickedUp")
            return BadRequest(new { Message = $"Nie można doręczyć paczki w statusie: {delivery.Status}" });

        delivery.Status = "Delivered";
        delivery.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _kafka.PublishEventAsync(new ShipmentEvent
        {
            EventId = Guid.NewGuid(),
            EventType = EventTypes.ShipmentDelivered,
            TrackingNumber = delivery.TrackingNumber,
            OccurredAt = delivery.UpdatedAt,
            Details = "Przesyłka doręczona do odbiorcy"
        });

        return Ok(delivery);
    }
}