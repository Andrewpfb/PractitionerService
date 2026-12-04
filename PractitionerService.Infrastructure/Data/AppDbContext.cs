using Microsoft.EntityFrameworkCore;
using PractitionerService.Domain.Entities;

namespace PractitionerService.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Practitioner> Practitioners => Set<Practitioner>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Practitioner>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.Property(e => e.Version).IsConcurrencyToken();

            entity.Property<NpgsqlTypes.NpgsqlTsVector>("SearchVector")
            .HasComputedColumnSql("to_tsvector('russian', coalesce(\"FirstName\", '') || ' ' || coalesce(\"LastName\", ''))", stored: true);

            entity.HasIndex(e => e.SourceEventId)
            .IsUnique()
            .HasFilter("\"SourceEventId\" IS NOT NULL");

            entity.HasIndex(e => e.IsActive);

            entity.HasIndex("SearchVector")
            .HasMethod("GIN");
        });
    }
}