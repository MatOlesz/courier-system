using System.Text.Json;
using Confluent.Kafka;
using CourierService.Data;
using CourierService.Models;
using CourierSystem.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CourierService.Services;

//Nasłuchuje zdarzeń ShipmentCreated i dodaje nowe paczki do listy zadań kuriera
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
                GroupId = "courier-service-group",
                AutoOffsetReset = AutoOffsetReset.Earliest
            };

            using var consumer = new ConsumerBuilder<string, string>(config).Build();
            consumer.Subscribe(KafkaTopics.ShipmentEvents);

            _logger.LogInformation("CourierService nasłuchuje tematu: {Topic}", KafkaTopics.ShipmentEvents);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = consumer.Consume(stoppingToken);
                    var shipmentEvent = JsonSerializer.Deserialize<ShipmentEvent>(result.Message.Value);

                    //Dla kuriera ważne są tylko nowo nadane paczki (ShipmentCreated)
                    if (shipmentEvent is null || shipmentEvent.EventType != EventTypes.ShipmentCreated)
                        continue;

                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<CourierDbContext>();

                    //Idempotentność, czyli ignorowanie duplikatów
                    if (await db.ProcessedEvents.AnyAsync(e => e.EventId == shipmentEvent.EventId, stoppingToken))
                    {
                        _logger.LogWarning("Zignorowano duplikat zdarzenia: {EventId}", shipmentEvent.EventId);
                        continue;
                    }

                    db.ProcessedEvents.Add(new ProcessedEvent { EventId = shipmentEvent.EventId });
                    db.Deliveries.Add(new Delivery
                    {
                        TrackingNumber = shipmentEvent.TrackingNumber,
                        RecipientName = shipmentEvent.RecipientName ?? "",
                        RecipientAddress = shipmentEvent.RecipientAddress ?? "",
                        Status = "ReadyForPickup",
                        UpdatedAt = DateTime.UtcNow
                    });

                    await db.SaveChangesAsync(stoppingToken);

                    _logger.LogInformation("Dodano nową paczkę do obsługi kuriera: {TrackingNumber}", shipmentEvent.TrackingNumber);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Błąd podczas przetwarzania zdarzenia w CourierService");
                }
            }

            consumer.Close();
        }, stoppingToken);
    }
}