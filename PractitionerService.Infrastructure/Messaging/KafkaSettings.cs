namespace PractitionerService.Infrastructure.Messaging;

public sealed class KafkaSettings
{
    public const string SectionName = "Kafka";
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string Topic { get; set; } = "practitioners-import";
    public string DlqTopic { get; set; } = "practitioners-import-dlq";
    public string GroupId { get; set; } = "practitioner-service-group";
}