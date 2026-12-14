using System.ComponentModel.DataAnnotations;

namespace RecipientService.Models;

//Tabela zapamiętująca przetworzone EventId - chroni przed duplikatami z Kafki
public class ProcessedEvent
{
    [Key]
    public Guid EventId { get; set; }

    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}