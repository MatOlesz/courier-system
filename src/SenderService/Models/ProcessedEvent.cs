using System.ComponentModel.DataAnnotations;

namespace SenderService.Models;

public class ProcessedEvent
{
    [Key]
    public Guid EventId { get; set; }
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}