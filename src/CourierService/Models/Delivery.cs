namespace CourierService.Models;

//Reprezentuje przesyłkę przypisaną do obsługi kurierskiej w bazie courier_db
public class Delivery
{
    public int Id { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientAddress { get; set; } = string.Empty;

    //Tutaj są statusy: ReadyForPickup -> PickedUp -> Delivered
    public string Status { get; set; } = "ReadyForPickup";

    //Licznik nieudanych prób doręczenia
    public int FailedAttempts { get; set; } = 0;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}