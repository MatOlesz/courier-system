namespace RecipientService.Models;

//Pojedynczy wpis w historii śledzenia przesyłki w bazie recipient_db
public class TrackingHistoryItem
{
    public int Id { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime OccurredAt { get; set; }
}