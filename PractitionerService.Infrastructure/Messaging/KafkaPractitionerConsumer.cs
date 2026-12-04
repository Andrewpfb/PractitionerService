using System.Linq.Expressions;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PractitionerService.Application.DTOs;
using PractitionerService.Application.Interfaces;

namespace PractitionerService.Infrastructure.Messaging;

public class KafkaPractitionerConsumer(IOptions<KafkaSettings> settings, IServiceScopeFactory serviceScopeFactory, ILogger<KafkaPractitionerConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        var config = new ConsumerConfig()
        {
            BootstrapServers = settings.Value.BootstrapServers,
            GroupId = settings.Value.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<Ignore, string>(config).Build();
        consumer.Subscribe(settings.Value.Topic);

        logger.LogInformation($"Kafka consumer subscribed to Topic '{settings.Value.Topic}'");

        var jsonSerializeOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var consumeResult = consumer.Consume(stoppingToken);
                if (consumeResult?.Message?.Value is null)
                {
                    continue;
                }
                var importEvent = JsonSerializer.Deserialize<PractitionerImportEvent>(
                    consumeResult.Message.Value,
                    jsonSerializeOptions
                );

                if (importEvent is null || string.IsNullOrWhiteSpace(importEvent.SourceEventId))
                {
                    logger.LogWarning("Invalid message format, skipping offset {Offset}", consumeResult.Offset);
                    consumer.Commit(consumeResult);
                    continue;
                }

                await using var scope = serviceScopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IPractitionerService>();

                var created = await service.ImportFromBrokerEventAsync(importEvent, stoppingToken);
                if (created)
                {
                    logger.LogInformation($"Imported practitioner from event {importEvent.SourceEventId}");
                }
                else
                {
                    logger.LogInformation("Duplicate event {EventId} skipped (idempotency)", importEvent.SourceEventId);
                }

                consumer.Commit(consumeResult);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ConsumeException ex)
            {
                logger.LogError(ex, $"Kafka consume error:{ex.Error.Reason}");
                await Task.Delay(2000, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while processing Kafka message");
                await Task.Delay(1000, stoppingToken);
            }
        }

        consumer.Close();
    }
}