using System.ComponentModel.DataAnnotations;

namespace PractitionerService.Application.Models.Dto;

public sealed record PractitionerImportEventDto : BasePractitionerDto
{
    [Required]
    [StringLength(256)]
    public string SourceEventId { get; init; } = string.Empty;
}