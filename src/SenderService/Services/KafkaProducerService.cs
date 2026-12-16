using System.Text.Json;
using Confluent.Kafka;
using CourierSystem.Contracts;

namespace SenderService.Services;

//Serwis odpowiedzialny za wysyłanie zdarzeń do Apache Kafka
public class KafkaProducerService
{
    private readonly IProducer<string, string> _producer;

    public KafkaProducerService()
    {
        var config = new ProducerConfig
        {
            //Adres brokera Kafki z docker-compose.yml
            BootstrapServers = "localhost:9092"
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }
    //Serializacja obiektu ShipmentEvent do JSON i wysyłanie go do Kafki
    public async Task PublishEventAsync(ShipmentEvent shipmentEvent)
    {
        //Zamieniamy obiekt C# na tekst JSON
        var messageValue = JsonSerializer.Serialize(shipmentEvent);

        var message = new Message<string, string>
        {
            //Kluczem wiadomości jest numer przesyłki 
            //Gwarantuje, że wszystkie zdarzenia tej samej paczki trafią na tę samą partycję
            Key = shipmentEvent.TrackingNumber,
            Value = messageValue
        };

        //Wysyła wiadomość na wspólny temat "shipment-events"
        await _producer.ProduceAsync(KafkaTopics.ShipmentEvents, message);
    }
}