using PractitionerService.Application.Models.Dto;
using PractitionerService.Application.Models.Fhir;

namespace PractitionerService.Application.Interfaces;

public interface IPractitionerService
{
    Task<FhirPractitioner?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<FhirBundle<FhirPractitioner>> SearchAsync(
        string? name, string? speciality, string? placeOfWork, bool? isActive,
        int page, int pageSize, string baseUrl, CancellationToken ct = default);
    Task<(FhirPractitioner Resource, int StatusCode)> CreateAsync(
        CreatePractitionerRequestDto dto, Guid? idempotencyKey, CancellationToken ct = default);
    Task<UpdateResult> UpdateAsync(
        Guid id, UpdatePractitionerRequestDto dto, int? expectedVersion, CancellationToken ct = default);
    Task<DeleteStatus> DeleteAsync(Guid id, CancellationToken ct = default);

    Task<bool> ImportFromBrokerEventAsync(PractitionerImportEventDto importEvent, CancellationToken ct);
}

public enum UpdateStatus { Success, NotFound, PreconditionFailed, ConcurrencyConflict }

public enum DeleteStatus { Success, NotFound, ConcurrencyConflict }

public sealed record UpdateResult(UpdateStatus Status, FhirPractitioner? Resource = null);