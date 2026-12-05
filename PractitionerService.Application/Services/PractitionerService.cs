using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using PractitionerService.Application.Interfaces;
using PractitionerService.Application.Mappings;
using PractitionerService.Application.Models.Dto;
using PractitionerService.Application.Models.Fhir;
using PractitionerService.Domain.Entities;

namespace PractitionerService.Application.Services;

public class PractitionerService(IPractitionerRepository _practitionerRepository, ICacheService _cacheService, ILogger<PractitionerService> _logger) : IPractitionerService
{
    public async Task<(FhirPractitioner Resource, int StatusCode)> CreateAsync(CreatePractitionerRequestDto dto, Guid? idempotencyKey, CancellationToken ct = default)
    {
        if (idempotencyKey.HasValue)
        {
            var existingRecord = await _practitionerRepository.GetIdempotencyRecordAsync(idempotencyKey.Value, ct);
            if (existingRecord is not null)
            {
                _logger.LogInformation("Record already exists for key {IdempotencyKey}", idempotencyKey);
                var cachedResource = JsonSerializer.Deserialize<FhirPractitioner>(existingRecord.ResponseBody)!;
                return (cachedResource, existingRecord.ResponseStatusCode);
            }
        }

        var entity = dto.ToEntity();
        await _practitionerRepository.AddAsync(entity, ct);

        var fhirResponse = entity.ToFhir();

        if (idempotencyKey.HasValue)
        {
            await _practitionerRepository.AddIdempotencyRecordAsync(new IdempotencyRecord
            {
                Id = idempotencyKey.Value,
                RequestPath = "/fhir/practitioner",
                ResponseStatusCode = (int)HttpStatusCode.Created,
                ResponseBody = JsonSerializer.Serialize(fhirResponse)
            }, ct);
        }

        var result = await _practitionerRepository.SaveChangesAsync(ct);
        _logger.LogInformation("Created practitioner {PractitionerId} ({Speciality})", entity.Id, entity.Speciality);

        return (fhirResponse, result ? (int)HttpStatusCode.Created : (int)HttpStatusCode.Conflict);
    }

    public async Task<DeleteStatus> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _practitionerRepository.GetByIdAsync(id, true, ct);
        if (entity is null)
        {
            return DeleteStatus.NotFound;
        }

        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.Version++;

        if (await _practitionerRepository.SaveChangesAsync(ct))
        {
            _logger.LogInformation("Deleted practitioner {PractitionerId}", id);
            await _cacheService.RemoveAsync(GetCacheKey(id), ct);
            return DeleteStatus.Success;
        }
        else
        {
            return DeleteStatus.ConcurrencyConflict;
        }
    }

    public async Task<FhirPractitioner?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var cacheKey = GetCacheKey(id);
        var cached = await _cacheService.GetAsync<FhirPractitioner>(cacheKey, ct);
        if (cached is not null)
        {
            return cached;
        }

        var entity = await _practitionerRepository.GetByIdAsync(id, false, ct);
        if (entity is null)
        {
            return null;
        }

        var fhirModel = entity.ToFhir();
        await _cacheService.SetAsync(cacheKey, fhirModel, ct: ct);

        return fhirModel;
    }

    public async Task<FhirBundle<FhirPractitioner>> SearchAsync(string? name, string? speciality, string? placeOfWork, bool? isActive, int page, int pageSize, string baseUrl, CancellationToken ct = default)
    {
        var (items, total) = await _practitionerRepository.SearchAsync(name, speciality, placeOfWork, isActive, page, pageSize, ct);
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
        var entity = await _practitionerRepository.GetByIdAsync(id, true, ct);
        if (entity is null)
        {
            return new UpdateResult(UpdateStatus.NotFound);
        }

        if (expectedVersion.HasValue && entity.Version != expectedVersion.Value)
        {
            _logger.LogWarning("Version mismatch for practitioner {PractitionerId}. Expected {Expected}, actual {Actual}", id, expectedVersion, entity.Version);
            return new UpdateResult(UpdateStatus.PreconditionFailed);
        }

        entity.UpdateFrom(dto);

        var saved = await _practitionerRepository.SaveChangesAsync(ct);
        if (!saved)
        {
            return new UpdateResult(UpdateStatus.ConcurrencyConflict);
        }

        _logger.LogInformation("Updated practitioner {PractitionerId}. New version: {Version}", entity.Id, entity.Version);
        await _cacheService.RemoveAsync(GetCacheKey(id), ct);
        return new UpdateResult(UpdateStatus.Success, entity.ToFhir());
    }


    public async Task<bool> ImportFromBrokerEventAsync(PractitionerImportEventDto importEvent, CancellationToken ct)
    {
        if (await _practitionerRepository.ExistsBySourceEventIdAsync(importEvent.SourceEventId, ct))
        {
            return false;
        }

        var entity = new Practitioner
        {
            Id = Guid.NewGuid(),
            FirstName = importEvent.FirstName,
            LastName = importEvent.LastName,
            Phone = importEvent.Phone,
            Speciality = importEvent.Speciality,
            PlaceOfWork = importEvent.PlaceOfWork,
            Email = importEvent.Email,
            IsActive = importEvent.IsActive,
            SourceEventId = importEvent.SourceEventId
        };

        await _practitionerRepository.AddAsync(entity, ct);

        return await _practitionerRepository.SaveChangesAsync(ct);
    }

    private static string GetCacheKey(Guid id) => $"practitioner:{id}";
}