using System.Text.Json;
using Confluent.Kafka;
using CourierSystem.Contracts;
using Microsoft.EntityFrameworkCore;
using SenderService.Data;
using SenderService.Models;

namespace SenderService.Services;

//Nasłuchuje zdarzeń ShipmentReturned i aktualizuje status paczki u Nadawcy
public class KafkaConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<KafkaConsumerService> _logger;

    public KafkaConsumerService(IServiceScopeFactory scopeFactory, ILogger<KafkaConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Run(async () =>
        {
            var config = new ConsumerConfig
            {
                BootstrapServers = "localhost:9092",
                GroupId = "sender-service-group",
                AutoOffsetReset = AutoOffsetReset.Earliest
            };

            using var consumer = new ConsumerBuilder<string, string>(config).Build();
            consumer.Subscribe(KafkaTopics.ShipmentEvents);

            _logger.LogInformation("SenderService nasłuchuje zwrotów na temacie: {Topic}", KafkaTopics.ShipmentEvents);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = consumer.Consume(stoppingToken);
                    var shipmentEvent = JsonSerializer.Deserialize<ShipmentEvent>(result.Message.Value);

                    //Nadawca jest zainteresowany zdarzeniem zwrotu paczki (ShipmentReturned)
                    if (shipmentEvent is null || shipmentEvent.EventType != EventTypes.ShipmentReturned)
                        continue;

                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<SenderDbContext>();

                    //Sprawdzenie idempotentności
                    if (await db.ProcessedEvents.AnyAsync(e => e.EventId == shipmentEvent.EventId, stoppingToken))
                    {
                        _logger.LogWarning("Zignorowano duplikat zdarzenia zwrotu: {EventId}", shipmentEvent.EventId);
                        continue;
                    }

                    var shipment = await db.Shipments
                        .FirstOrDefaultAsync(s => s.TrackingNumber == shipmentEvent.TrackingNumber, stoppingToken);

                    if (shipment is not null)
                    {
                        shipment.Status = "Returned";
                    }

                    db.ProcessedEvents.Add(new ProcessedEvent { EventId = shipmentEvent.EventId });
                    await db.SaveChangesAsync(stoppingToken);

                    _logger.LogInformation("Zaktualizowano status paczki {TrackingNumber} na Returned", shipmentEvent.TrackingNumber);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Błąd podczas przetwarzania zdarzenia w SenderService");
                }
            }

            consumer.Close();
        }, stoppingToken);
    }
}