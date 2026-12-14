using System.Text.Json;
using Confluent.Kafka;
using CourierSystem.Contracts;
using Microsoft.EntityFrameworkCore;
using RecipientService.Data;
using RecipientService.Models;

namespace RecipientService.Services;

//Serwis działający w tle - nasłuchuje wszystkich zdarzeń z Kafki i buduje historię dla Odbiorcy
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
        //Uruchamia pętlę konsumenta na osobnym wątku, żeby nie blokować startu Web API
        await Task.Run(async () =>
        {
            var config = new ConsumerConfig
            {
                BootstrapServers = "localhost:9092",
                GroupId = "recipient-service-group",
                AutoOffsetReset = AutoOffsetReset.Earliest
            };

            using var consumer = new ConsumerBuilder<string, string>(config).Build();
            consumer.Subscribe(KafkaTopics.ShipmentEvents);

            _logger.LogInformation("RecipientService nasłuchuje tematu: {Topic}", KafkaTopics.ShipmentEvents);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = consumer.Consume(stoppingToken);
                    var shipmentEvent = JsonSerializer.Deserialize<ShipmentEvent>(result.Message.Value);

                    if (shipmentEvent is null) continue;

                    //Tworzymy nowy scope DI, aby bezpiecznie użyć DbContextu w tle
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<RecipientDbContext>();

                    //IDEMPOTENTNOŚĆ: czy to zdarzenie było już przetworzone?
                    var alreadyProcessed = await db.ProcessedEvents
                        .AnyAsync(e => e.EventId == shipmentEvent.EventId, stoppingToken);

                    if (alreadyProcessed)
                    {
                        _logger.LogWarning("Zignorowano duplikat zdarzenia: {EventId}", shipmentEvent.EventId);
                        continue;
                    }

                    //Zapis EventId oraz wpis w historii w jednej transakcji
                    db.ProcessedEvents.Add(new ProcessedEvent { EventId = shipmentEvent.EventId });
                    db.TrackingHistory.Add(new TrackingHistoryItem
                    {
                        TrackingNumber = shipmentEvent.TrackingNumber,
                        EventType = shipmentEvent.EventType,
                        Details = shipmentEvent.Details,
                        OccurredAt = shipmentEvent.OccurredAt
                    });

                    await db.SaveChangesAsync(stoppingToken);

                    _logger.LogInformation(
                        "Zapisano zdarzenie {EventType} dla paczki {TrackingNumber}",
                        shipmentEvent.EventType, shipmentEvent.TrackingNumber);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Błąd podczas przetwarzania zdarzenia z Kafki");
                }
            }

            consumer.Close();
        }, stoppingToken);
    }
}