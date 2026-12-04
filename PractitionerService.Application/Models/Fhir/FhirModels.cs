using System.Text.Json.Serialization;
using PractitionerService.Domain.Entities;

namespace PractitionerService.Application.Models.Fhir;

public sealed record FhirPractitioner
{
    [JsonPropertyName("resourceType")]
    public string ResourceType => "Practitioner";

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("meta")]
    public FhirMeta Meta { get; set; } = new();

    [JsonPropertyName("active")]
    public bool Active { get; set; }

    [JsonPropertyName("name")]
    public List<FhirHumanName> Name { get; set; } = [];

    [JsonPropertyName("telecom")]
    public List<FhirContactPoint> Telecom { get; set; } = [];

    [JsonPropertyName("qualification")]
    public List<FhirQualification> Qualification { get; set; } = [];

    [JsonPropertyName("extension")]
    public List<FhirExtension> Extension { get; set; } = [];

    public static FhirPractitioner FromEntity(Practitioner p) => new()
    {
        Id = p.Id.ToString(),
        Active = p.IsActive,
        Meta = new FhirMeta
        {
            VersionId = p.Version.ToString(),
            LastUpdated = p.UpdatedAt ?? p.CreatedAt
        },
        Name =
        [
            new() {
                Family = p.LastName,
                Given = [p.FirstName]}
        ],
        Telecom =
        [
            new() {System = "phone", Value = p.Phone},
            new() {System = "email", Value = p.Email}
        ],
        Qualification =
        [
            new() {Code = new FhirCodeableConcept {Text = p.Speciality}}
        ],
        Extension =
        [
            new() {Url = "https://example.org", ValueString = p.PlaceOfWork}
        ]
    };
}

public sealed record FhirMeta
{
    [JsonPropertyName("versionId")]
    public string VersionId { get; set; } = "1";
    [JsonPropertyName("lastUpdated")]
    public DateTime LastUpdated { get; set; }
}

public sealed record FhirHumanName
{
    [JsonPropertyName("use")]
    public string Use => "official";
    [JsonPropertyName("family")]
    public string Family { get; set; } = string.Empty;
    [JsonPropertyName("given")]
    public List<string> Given { get; set; } = [];
}

public sealed record FhirContactPoint
{
    [JsonPropertyName("system")]
    public string System { get; set; } = string.Empty;
    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;
}

public sealed record FhirQualification
{
    [JsonPropertyName("code")]
    public FhirCodeableConcept Code { get; set; } = new();
}

public sealed record FhirCodeableConcept
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

public sealed record FhirExtension
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;
    [JsonPropertyName("valueString")]
    public string ValueString { get; set; } = string.Empty;
}

public sealed record FhirBundle<T>
{
    [JsonPropertyName("resourceType")]
    public string ResourceType => "Bundle";
    [JsonPropertyName("type")]
    public string Type => "searchset";
    [JsonPropertyName("total")]
    public int Total { get; set; }
    [JsonPropertyName("entry")]
    public List<FhirBundleEntry<T>> Entry { get; set; } = [];
}

public sealed record FhirBundleEntry<T>
{
    [JsonPropertyName("fullUrl")]
    public string FullUrl { get; set; } = string.Empty;
    [JsonPropertyName("resource")]
    public T Resource { get; set; } = default!;
}