using System.Net;
using System.Text.Json;
using PractitionerService.Application.Interfaces;
using PractitionerService.Application.Mappings;
using PractitionerService.Application.Models.Dto;
using PractitionerService.Application.Models.Fhir;
using PractitionerService.Domain.Entities;

namespace PractitionerService.Application.Services;

public class PractitionerService(IPractitionerRepository practitionerRepository) : IPractitionerService
{

    public async Task<(FhirPractitioner Resource, int StatusCode)> CreateAsync(CreatePractitionerRequestDto dto, Guid? idempotencyKey, CancellationToken ct = default)
    {
        if (idempotencyKey.HasValue)
        {
            var existingRecord = await practitionerRepository.GetIdempotencyRecordAsync(idempotencyKey.Value, ct);
            if (existingRecord is not null)
            {
                var cachedResource = JsonSerializer.Deserialize<FhirPractitioner>(existingRecord.ResponseBody)!;
                return (cachedResource, existingRecord.ResponseStatusCode);
            }
        }

        var entity = dto.ToEntity();
        await practitionerRepository.AddAsync(entity, ct);

        var fhirResponse = entity.ToFhir();

        if (idempotencyKey.HasValue)
        {
            await practitionerRepository.AddIdempotencyRecordAsync(new IdempotencyRecord()
            {
                Id = idempotencyKey.Value,
                RequestPath = "/fhir/practitioner",
                ResponseStatusCode = (int)HttpStatusCode.Created,
                ResponseBody = JsonSerializer.Serialize(fhirResponse)
            }, ct);
        }

        await practitionerRepository.SaveChangesAsync(ct);
        return (fhirResponse, (int)HttpStatusCode.Created);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await practitionerRepository.GetByIdAsync(id, true, ct);
        if (entity is null)
        {
            return false;
        }

        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.Version++;

        return await practitionerRepository.SaveChangesAsync(ct);
    }

    public async Task<FhirPractitioner?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await practitionerRepository.GetByIdAsync(id, false, ct);
        return entity?.ToFhir();
    }

    public async Task<FhirBundle<FhirPractitioner>> SearchAsync(string? speciality, string? placeOfWork, bool? isActive, int page, int pageSize, string baseUrl, CancellationToken ct = default)
    {
        var (items, total) = await practitionerRepository.SearchAsync(speciality, placeOfWork, isActive, page, pageSize, ct);
        return new FhirBundle<FhirPractitioner>
        {
            Total = total,
            Entry = [.. items.Select(p => new FhirBundleEntry<FhirPractitioner>
            {
                FullUrl = $"{baseUrl}/{p.Id}",
                Resource = p.ToFhir()
            })]
        };
    }

    public async Task<UpdateResult> UpdateAsync(Guid id, UpdatePractitionerRequestDto dto, int? expectedVersion, CancellationToken ct = default)
    {
        var entity = await practitionerRepository.GetByIdAsync(id, true, ct);
        if (entity is null)
        {
            return new UpdateResult(UpdateStatus.NotFound);
        }

        if (expectedVersion.HasValue && entity.Version != expectedVersion.Value)
        {
            return new UpdateResult(UpdateStatus.PreconditionFailed);
        }

        entity.UpdateFrom(dto);

        var saved = await practitionerRepository.SaveChangesAsync(ct);
        if (!saved)
        {
            return new UpdateResult(UpdateStatus.ConcurrencyConflict);
        }

        return new UpdateResult(UpdateStatus.Success, entity.ToFhir());
    }
}