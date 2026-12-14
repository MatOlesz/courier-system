using System.Text.Json;
using Confluent.Kafka;
using CourierSystem.Contracts;

namespace CourierService.Services;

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

    public async Task PublishEventAsync(ShipmentEvent shipmentEvent)
    {
        var messageValue = JsonSerializer.Serialize(shipmentEvent);

        var message = new Message<string, string>
        {
            Key = shipmentEvent.TrackingNumber,
            Value = messageValue
        };

        await _producer.ProduceAsync(KafkaTopics.ShipmentEvents, message);
    }
}