using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PractitionerService.Application.Models.Dto;
using PractitionerService.Application.Interfaces;

namespace PractitionerService.Infrastructure.Messaging;

public class KafkaPractitionerConsumer(KafkaPractitionerProducer _producer, IOptions<KafkaSettings> _settings, IServiceScopeFactory _serviceScopeFactory, ILogger<KafkaPractitionerConsumer> _logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await Task.Yield();

        var config = new ConsumerConfig()
        {
            BootstrapServers = _settings.Value.BootstrapServers,
            GroupId = _settings.Value.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            AllowAutoCreateTopics = true
        };

        using var consumer = new ConsumerBuilder<Ignore, string>(config).Build();
        consumer.Subscribe(_settings.Value.Topic);

        _logger.LogInformation("Kafka consumer subscribed to Topic '{Topic}'", _settings.Value.Topic);

        var jsonSerializeOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        while (!ct.IsCancellationRequested)
        {
            try
            {
                var consumeResult = consumer.Consume(ct);
                if (consumeResult?.Message?.Value is null)
                {
                    continue;
                }

                PractitionerImportEventDto? importEvent = null;
                string rawMessage = consumeResult.Message.Value;

                try
                {
                    importEvent = JsonSerializer.Deserialize<PractitionerImportEventDto>(
                        consumeResult.Message.Value,
                        jsonSerializeOptions
                    );
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Invalid message on {Offset}. Routing to DLQ.", consumeResult.Offset);

                    await _producer.PublishToDlqAsync(rawMessage, $"Malformed JSON: {ex.Message}", consumeResult.Topic, consumeResult.Offset, ct);
                    consumer.Commit(consumeResult);
                    continue;
                }

                var validationResults = new List<ValidationResult>();
                if (importEvent is null || !await Validator.TryValidateObjectAsync(importEvent, new ValidationContext(importEvent), validationResults, true, ct))
                {
                    var errors = importEvent is null ? "Null payload" : string.Join("; ", validationResults.Select(r => r.ErrorMessage));
                    _logger.LogWarning("Invalid message at offset {Offset}: {Errors}. Skipping.", consumeResult.Offset, errors);

                    await _producer.PublishToDlqAsync(rawMessage, $"Validation failed: {errors}", consumeResult.Topic, consumeResult.Offset, ct);
                    consumer.Commit(consumeResult);
                    continue;
                }

                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IPractitionerService>();

                var created = await service.ImportFromBrokerEventAsync(importEvent, ct);
                if (created)
                {
                    _logger.LogInformation("Imported practitioner from message {event}", importEvent.SourceEventId);
                }
                else
                {
                    _logger.LogInformation("Duplicate message {EventId} skipped (idempotency)", importEvent.SourceEventId);
                }

                consumer.Commit(consumeResult);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka consume error:{errorReason}", ex.Error.Reason);
                await Task.Delay(2000, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while processing Kafka message");
                await Task.Delay(1000, ct);
            }
        }

        consumer.Close();
    }
}