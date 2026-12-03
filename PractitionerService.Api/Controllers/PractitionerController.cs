using System.Security.AccessControl;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PractitionerService.Application.Mappings;
using PractitionerService.Application.Models.Dto;
using PractitionerService.Application.Models.Fhir;
using PractitionerService.Domain.Entities;
using PractitionerService.Infrastructure.Data;


namespace PractitionerService.Api.Controllers;


[ApiController]
[Route("fhir/[controller]")]
public class PractitionerController : ControllerBase
{
    private readonly AppDbContext _db;

    public PractitionerController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("{id:guid}")]
    [Produces("application/fhir+json", "application/json")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var practitioner = await _db.Practitioners.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);

        if (practitioner is null)
        {
            return NotFound(
                new
                {
                    resourceType = "OperationOutcome",
                    issue = new[]
                    {
                        new {
                                severity = "error",
                                code = "not-found",
                                diagnostics = "Practitioner not found"
                            }
                    }
                });
        }

        Response.Headers.ETag = $"W/\"{practitioner.Version}\"";
        return Ok(FhirPractitioner.FromEntity(practitioner));
    }

    [HttpGet]
    [Produces("application/fhir+json", "application/json")]
    public async Task<IActionResult> Search(
        [FromQuery] string? speciality,
        [FromQuery] string? placeOfWork,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var query = _db.Practitioners.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(speciality))
        {
            query = query.Where(x => x.Speciality.Contains(speciality, StringComparison.CurrentCultureIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(placeOfWork))
        {
            query = query.Where(x => x.PlaceOfWork.Contains(placeOfWork, StringComparison.CurrentCultureIgnoreCase));
        }

        if (isActive.HasValue)
        {
            query = query.Where(x => x.IsActive == isActive.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
        .OrderBy(p => p.LastName)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(ct);

        var baseUrl = $"{Request.Scheme}://{Request.Host}/fhir/Practitioner";
        var bundle = new FhirBundle<FhirPractitioner>
        {
            Total = total,
            Entry = [.. items.Select(p => new FhirBundleEntry<FhirPractitioner>
            {
                FullUrl = $"{baseUrl}/{p.Id}",
                Resource = FhirPractitioner.FromEntity(p)
            })]
        };

        return Ok(bundle);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePractitionerRequestDto createPractitionerRequest,
    [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey, CancellationToken ct)
    {
        if (idempotencyKey.HasValue)
        {
            var existingRecord = await _db.IdempotencyRecords.FindAsync(new object[] { idempotencyKey.Value }, ct);
            if (existingRecord is not null)
            {
                return StatusCode(existingRecord.ResponseStatusCode, JsonSerializer.Deserialize<object>(existingRecord.ResponseBody));
            }
        }

        var entity = createPractitionerRequest.ToEntity();
        _db.Practitioners.Add(entity);

        var fhirResponse = entity.ToFhir();
        if (idempotencyKey.HasValue)
        {
            _db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                Id = idempotencyKey.Value,
                RequestPath = Request.Path,
                ResponseStatusCode = StatusCodes.Status201Created,
                ResponseBody = JsonSerializer.Serialize(fhirResponse)
            });
        }

        await _db.SaveChangesAsync(ct);

        Response.Headers.ETag = $"W/\"{entity.Version}\"";
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, fhirResponse);
    }

    [HttpPut]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePractitionerRequestDto updatePractitionerRequest, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct)
    {
        var entity = await _db.Practitioners.FirstOrDefaultAsync(p => p.Id == id);

        if (entity is null)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(ifMatch))
        {
            var expectedVersion = ifMatch.Replace("W/", "").Trim('"');
            if (expectedVersion != entity.Version.ToString())
            {
                return StatusCode(StatusCodes.Status412PreconditionFailed, "Version mismatch");
            }
        }

        entity.UpdateFrom(updatePractitionerRequest);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("Record was modified by another transaction.");
        }

        Response.Headers.ETag = $"W/\"{entity.Version}\"";
        return Ok(FhirPractitioner.FromEntity(entity));
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await _db.Practitioners.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (entity is null)
        {
            return NotFound();
        }

        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.Version++;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}