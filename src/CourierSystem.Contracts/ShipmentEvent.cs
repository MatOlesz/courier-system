namespace CourierSystem.Contracts;

//Nazwa głównego tematu w Kafce, przez który komunikują się moduły
public static class KafkaTopics
{
    public const string ShipmentEvents = "shipment-events";
}

//Stałe z nazwami typów zdarzeń (żeby uniknąć literówek w kodzie)
public static class EventTypes
{
    public const string ShipmentCreated = "ShipmentCreated";
    public const string ShipmentPickedUp = "ShipmentPickedUp";
    public const string ShipmentDelivered = "ShipmentDelivered";
    public const string DeliveryAttemptFailed = "DeliveryAttemptFailed";
    public const string ShipmentReturned = "ShipmentReturned";
}

//Główna struktura zdarzenia wysyłanego do Kafki (jako JSON)
public record ShipmentEvent
{
    //Unikalny identyfikator zdarzenia — kluczowy dla idempotentności (czyli poprostu ochrona przed duplikatami)
    public Guid EventId { get; init; } = Guid.NewGuid();

    //Typ zdarzenia (jedna ze stałych z klasy EventTypes)
    public string EventType { get; init; } = string.Empty;

    //Numer przesyłki - używany też jako klucz wiadomości w Kafce (gwarancja kolejności, żeby wszystkie zdarzenia trafiały na tę samą partycję)
    public string TrackingNumber { get; init; } = string.Empty;

    //Dokładny czas wystąpienia zdarzenia (w strefie UTC)
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    //Pola opcjonalne (wypełniane zależnie od typu zdarzenia)
    public string? RecipientName { get; init; }
    public string? RecipientAddress { get; init; }
    public string? Details { get; init; } //tu może być np. powód nieudanej próby doręczenia
}