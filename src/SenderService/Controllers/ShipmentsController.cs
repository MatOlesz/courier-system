using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SenderService.Data;
using SenderService.Models;

namespace SenderService.Controllers;

[ApiController]
[Route("api/[controller]")] //Adres to: /api/shipments
public class ShipmentsController : ControllerBase
{
    private readonly SenderDbContext _db;

    //Wstrzykiwanie zależności (Dependency Injection) - ASP.NET sam podaje nam obiekt bazy danych
    public ShipmentsController(SenderDbContext db)
    {
        _db = db;
    }

    //Dane, które musi wysłać użytkownik przy nadawaniu paczki i że nie podaje id, status i tracking number
    public record CreateShipmentRequest(string RecipientName, string RecipientAddress);

    //POST /api/shipments - tworzy nową paczkę, generuje jej numer i zapisuje w bazie danych
    [HttpPost]
    public async Task<IActionResult> CreateShipment([FromBody] CreateShipmentRequest request)
    {
        //Generujemy czytelny, unikalny numer przesyłki (pierwsze 8 znaków losowego GUID-a)
        var trackingNumber = $"PKG-{Guid.NewGuid().ToString()[..8].ToUpper()}";

        var shipment = new Shipment
        {
            TrackingNumber = trackingNumber,
            RecipientName = request.RecipientName,
            RecipientAddress = request.RecipientAddress,
            Status = "Created",
            CreatedAt = DateTime.UtcNow
        };

        _db.Shipments.Add(shipment);
        await _db.SaveChangesAsync(); //Zapis do PostgreSQL (wykonuje SQL INSERT)

        //Zwracamy kod 201 Created oraz utworzoną paczkę wraz z nadanym numerem
        return CreatedAtAction(nameof(GetAll), new { id = shipment.Id }, shipment);
    }

    //GET /api/shipments - zwraca listę wszystkich nadanych przesyłek
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var shipments = await _db.Shipments
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

        return Ok(shipments);
    }
}