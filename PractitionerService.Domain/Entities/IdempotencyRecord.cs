namespace PractitionerService.Domain.Entities;

public sealed record IdempotencyRecord
{
    public Guid Id { get; set; }
    public string RequestPath { get; set; } = string.Empty;
    public int ResponseStatusCode { get; set; }
    public string ResponseBody { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

}