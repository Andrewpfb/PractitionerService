namespace PractitionerService.Infrastructure.Caching;

public sealed class CacheSettings
{
    public const string SectionName = "Cache";
    public int ExpirationMinutes { get; set; } = 5;
}