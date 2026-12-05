using Microsoft.EntityFrameworkCore;
using Npgsql;
using PractitionerService.Application.Interfaces;
using PractitionerService.Domain.Entities;
using PractitionerService.Infrastructure.Data;

namespace PractitionerService.Infrastructure.Repositories;

public class PractitionerRepository(AppDbContext appDbContext) : IPractitionerRepository
{
    public async Task AddAsync(Practitioner practitioner, CancellationToken ct = default)
        => await appDbContext.Practitioners.AddAsync(practitioner, ct);

    public async Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken ct = default)
        => await appDbContext.IdempotencyRecords.AddAsync(record, ct);

    public async Task<bool> ExistsBySourceEventIdAsync(string sourceEventId, CancellationToken ct = default)
        => await appDbContext.Practitioners.IgnoreQueryFilters().AnyAsync(p => p.SourceEventId == sourceEventId, ct);

    public async Task<Practitioner?> GetByIdAsync(Guid id, bool trackChanges = false, CancellationToken ct = default)
    {
        var query = trackChanges ? appDbContext.Practitioners : appDbContext.Practitioners.AsNoTracking();
        return await query.FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<IdempotencyRecord?> GetIdempotencyRecordAsync(Guid key, CancellationToken ct = default)
        => await appDbContext.IdempotencyRecords.FindAsync([key], ct);

    public async Task<bool> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await appDbContext.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    public async Task<(IReadOnlyList<Practitioner> Items, int TotalCount)> SearchAsync(string? name, string? speciality, string? placeOfWork, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        var query = appDbContext.Practitioners.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(name))
        {
            var prefixQuery = string.Join(" & ", name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => $"{word}:*"));

            query = query.Where(p => EF.Property<NpgsqlTypes.NpgsqlTsVector>(p, "SearchVector").Matches(EF.Functions.ToTsQuery("russian", prefixQuery)));
        }

        if (!string.IsNullOrWhiteSpace(speciality))
        {
            query = query.Where(p => EF.Functions.ILike(p.Speciality, $"%{speciality}%"));
        }

        if (!string.IsNullOrWhiteSpace(placeOfWork))
        {
            query = query.Where(p => EF.Functions.ILike(p.PlaceOfWork, $"%{placeOfWork}%"));
        }

        if (isActive.HasValue)
        {
            query = query.Where(p => p.IsActive == isActive.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(p => p.LastName).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }
}