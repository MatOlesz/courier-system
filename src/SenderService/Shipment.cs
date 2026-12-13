namespace SenderService.Models;

//Reprezentuje tabelę "Shipments" w bazie danych sender_db
public class Shipment
{
    public int Id { get; set; } //Klucz główny nadawany automatycznie przez bazę

    //Unikalny numer przesyłki generowany przy nadaniu
    public string TrackingNumber { get; set; } = string.Empty;

    public string RecipientName { get; set; } = string.Empty;
    public string RecipientAddress { get; set; } = string.Empty;

    //Status widoczny u nadawcy (na starcie "Created", a po zwrocie zmienia się na "Returned")
    public string Status { get; set; } = "Created";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}