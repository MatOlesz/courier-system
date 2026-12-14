using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipientService.Data;

namespace RecipientService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TrackingController : ControllerBase
{
    private readonly RecipientDbContext _db;

    public TrackingController(RecipientDbContext db)
    {
        _db = db;
    }

    //GET /api/tracking/{trackingNumber} - aktualny status i pełna historia paczki
    [HttpGet("{trackingNumber}")]
    public async Task<IActionResult> GetByTrackingNumber(string trackingNumber)
    {
        var history = await _db.TrackingHistory
            .Where(h => h.TrackingNumber == trackingNumber)
            .OrderBy(h => h.OccurredAt)
            .ToListAsync();

        if (!history.Any())
            return NotFound(new { Message = $"Nie znaleziono przesyłki o numerze {trackingNumber}" });

        return Ok(new
        {
            TrackingNumber = trackingNumber,
            CurrentStatus = history.Last().EventType,
            History = history
        });
    }

    //GET /api/tracking - podgląd wszystkich zdarzeń w bazie Odbiorcy
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var all = await _db.TrackingHistory
            .OrderByDescending(h => h.OccurredAt)
            .ToListAsync();

        return Ok(all);
    }
}