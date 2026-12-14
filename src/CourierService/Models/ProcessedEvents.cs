using System.ComponentModel.DataAnnotations;

namespace CourierService.Models;

public class ProcessedEvent
{
    [Key]
    public Guid EventId { get; set; }
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}