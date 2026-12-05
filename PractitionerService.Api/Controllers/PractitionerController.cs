using Microsoft.AspNetCore.Mvc;
using PractitionerService.Application.Interfaces;
using PractitionerService.Application.Models.Dto;
using PractitionerService.Application.Models.Fhir;

namespace PractitionerService.Api.Controllers;

[ApiController]
[Route("fhir/[controller]")]
public class PractitionerController(IPractitionerService practitionerService) : ControllerBase
{
    private const int MaxPageSize = 100;

    [HttpGet("{id:guid}")]
    [Produces("application/fhir+json", "application/json")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await practitionerService.GetByIdAsync(id, ct);
        if (result is null)
        {
            return NotFound(CreateOperationOutcome("not-found", "Practitioner not found"));
        }

        return OkWithETag(result);
    }

    [HttpGet]
    [Produces("application/fhir+json", "application/json")]
    public async Task<IActionResult> Search(
        [FromQuery] string? name,
        [FromQuery] string? speciality,
        [FromQuery] string? placeOfWork,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        if (page < 1)
        {
            return BadRequest(CreateOperationOutcome("invalid", "Parameter 'page' must be greater than or equal to 1"));
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            return BadRequest(CreateOperationOutcome("invalid", $"Parameter 'pageSize' must be between 1 and {MaxPageSize}"));
        }

        var baseUrl = $"{Request.Scheme}://{Request.Host}/fhir/Practitioner";

        var bundle = await practitionerService.SearchAsync(name, speciality, placeOfWork, isActive, page, pageSize, baseUrl, ct);

        return Ok(bundle);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePractitionerRequestDto createPractitionerRequest,
    [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey, CancellationToken ct)
    {
        var (resource, statusCode) = await practitionerService.CreateAsync(createPractitionerRequest, idempotencyKey, ct);

        Response.Headers.ETag = $"W/\"{resource.Meta.VersionId}\"";
        return statusCode == StatusCodes.Status201Created
           ? CreatedAtAction(nameof(GetById), new { id = resource.Id }, resource)
           : StatusCode(statusCode, resource);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePractitionerRequestDto updatePractitionerRequest, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct)
    {
        int? expectedVersion = null;
        if (!string.IsNullOrWhiteSpace(ifMatch) && int.TryParse(ifMatch.Replace("W/", "").Trim('"'), out var parsed))
        {
            expectedVersion = parsed;
        }

        var result = await practitionerService.UpdateAsync(id, updatePractitionerRequest, expectedVersion, ct);

        return result.Status switch
        {
            UpdateStatus.NotFound => NotFound(CreateOperationOutcome("not-found", "Practitioner not found")),
            UpdateStatus.PreconditionFailed => StatusCode(StatusCodes.Status412PreconditionFailed, CreateOperationOutcome("conflict", "Version mismatch")),
            UpdateStatus.ConcurrencyConflict => Conflict(CreateOperationOutcome("conflict", "Record was modified by another transaction")),
            UpdateStatus.Success => OkWithETag(result.Resource!),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleteStatus = await practitionerService.DeleteAsync(id, ct);
        return deleteStatus switch
        {
            DeleteStatus.Success => NoContent(),
            DeleteStatus.NotFound => NotFound(CreateOperationOutcome("not-found", "Practitioner not found")),
            DeleteStatus.ConcurrencyConflict => Conflict(CreateOperationOutcome("conflict", "Record was modified by another transaction")),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };

    }

    private OkObjectResult OkWithETag(FhirPractitioner resource)
    {
        Response.Headers.ETag = $"W/\"{resource.Meta.VersionId}\"";
        return Ok(resource);
    }

    private static object CreateOperationOutcome(string code, string diagnostics) => new
    {
        resourceType = "OperationOutcome",
        issue = new[] { new { severity = "error", code, diagnostics } }
    };
}