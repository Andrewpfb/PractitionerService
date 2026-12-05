using System.ComponentModel.DataAnnotations;

namespace PractitionerService.Application.Models.Dto;

public sealed record PractitionerImportEventDto
{
    [Required]
    [StringLength(256)]
    public string SourceEventId { get; init; } = string.Empty;

    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, MinimumLength = 1)]
    public string FirstName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Surname is required")]
    [StringLength(100, MinimumLength = 1)]
    public string LastName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Phone is required")]
    [Phone]
    public string Phone { get; init; } = string.Empty;

    [Required(ErrorMessage = "Speciality is required")]
    [StringLength(150, MinimumLength = 2)]
    public string Speciality { get; init; } = string.Empty;

    [Required(ErrorMessage = "Place of work is required")]
    [StringLength(255, MinimumLength = 2)]
    public string PlaceOfWork { get; init; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}