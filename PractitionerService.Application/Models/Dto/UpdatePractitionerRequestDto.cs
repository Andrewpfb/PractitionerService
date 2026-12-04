using System.ComponentModel.DataAnnotations;

namespace PractitionerService.Application.Models.Dto;

public sealed record UpdatePractitionerRequestDto
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Surname is required")]
    [StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone is required")]
    [Phone]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Speciality is required")]
    [StringLength(150, MinimumLength = 2)]
    public string Speciality { get; set; } = string.Empty;

    [Required(ErrorMessage = "Place of work is required")]
    [StringLength(255, MinimumLength = 2)]
    public string PlaceOfWork { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public bool IsActive { get; set; }
}