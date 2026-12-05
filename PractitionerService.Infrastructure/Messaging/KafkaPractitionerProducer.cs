using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using PractitionerService.Application.Models.Dto;

namespace PractitionerService.Infrastructure.Messaging;

public class KafkaPractitionerProducer : IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;
    private readonly string _dlqTopic;

    public KafkaPractitionerProducer(IOptions<KafkaSettings> options)
    {
        _topic = options.Value.Topic;
        _dlqTopic = options.Value.DlqTopic;
        var config = new ProducerConfig { BootstrapServers = options.Value.BootstrapServers };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishAsync(PractitionerImportEventDto importEvent, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(importEvent);
        await _producer.ProduceAsync(_topic, new Message<string, string>
        {
            Key = importEvent.SourceEventId,
            Value = json
        }, ct);
    }

    public async Task PublishToDlqAsync(string rawPayload, string errorReason, string sourceTopic, long offset, CancellationToken ct = default)
    {
        var headers = new Headers
        {
            {"x-error-reason", GetBytes(errorReason)},
            {"x-source-topic", GetBytes(sourceTopic)},
            {"x-source-offset", GetBytes(offset.ToString())},
            {"x-failed-at-utc", GetBytes(DateTime.UtcNow.ToString())}
        };

        await _producer.ProduceAsync(_dlqTopic, new Message<string, string>
        {
            Key = Guid.NewGuid().ToString(),
            Value = rawPayload,
            Headers = headers
        }, ct);
    }

    public void Dispose()
    {
        _producer.Dispose();
        GC.SuppressFinalize(this);
    }

    private static byte[] GetBytes(string content) => Encoding.UTF8.GetBytes(content);
}