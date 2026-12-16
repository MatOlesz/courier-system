using System.Text.Json;
using Confluent.Kafka;
using CourierSystem.Contracts;

namespace CourierService.Services;
//Serwis odpowiedzialny za wysyłanie zdarzeń do Apache Kafka
public class KafkaProducerService
{
    private readonly IProducer<string, string> _producer;

    public KafkaProducerService()
    {
        var config = new ProducerConfig
        {
            BootstrapServers = "localhost:9092"
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }
    //Serializacja obiektu ShipmentEvent do JSON i wysyłanie go do Kafki
    public async Task PublishEventAsync(ShipmentEvent shipmentEvent)
    {
        var messageValue = JsonSerializer.Serialize(shipmentEvent);
        //Kluczem wiadomości jest numer przesyłki 
        //Gwarantuje, że wszystkie zdarzenia tej samej paczki trafią na tę samą partycję
        var message = new Message<string, string>
        {
            Key = shipmentEvent.TrackingNumber,
            Value = messageValue
        };

        await _producer.ProduceAsync(KafkaTopics.ShipmentEvents, message);
    }
}