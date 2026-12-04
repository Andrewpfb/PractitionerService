using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using PractitionerService.Application.DTOs;

namespace PractitionerService.Infrastructure.Messaging;

public class KafkaPractitionerProducer : IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;

    public KafkaPractitionerProducer(IOptions<KafkaSettings> options)
    {
        _topic = options.Value.Topic;
        var config = new ProducerConfig { BootstrapServers = options.Value.BootstrapServers };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishAsync(PractitionerImportEvent importEvent, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(importEvent);
        await _producer.ProduceAsync(_topic, new Message<string, string>
        {
            Key = importEvent.SourceEventId,
            Value = json
        }, ct);
    }

    public void Dispose()
    {
        _producer.Dispose();
        GC.SuppressFinalize(this);
    }
}