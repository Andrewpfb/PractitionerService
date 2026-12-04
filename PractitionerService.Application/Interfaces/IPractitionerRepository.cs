using PractitionerService.Domain.Entities;

namespace PractitionerService.Application.Interfaces;

public interface IPractitionerRepository
{
    Task<Practitioner?> GetByIdAsync(Guid id, bool trackChanges = false, CancellationToken ct = default);
    Task<(IReadOnlyList<Practitioner> Items, int TotalCount)> SearchAsync(
        string? name,
        string? speciality,
        string? placeOfWork,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct = default);
    Task<bool> ExistsBySourceEventIdAsync(string sourceEventId, CancellationToken ct = default);
    Task AddAsync(Practitioner practitioner, CancellationToken ct = default);

    Task<IdempotencyRecord?> GetIdempotencyRecordAsync(Guid key, CancellationToken ct = default);
    Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken ct = default);

    Task<bool> SaveChangesAsync(CancellationToken ct = default);
}