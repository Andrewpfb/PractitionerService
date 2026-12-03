using System.ComponentModel.DataAnnotations;


namespace PractitionerService.Application.Models.Dto;


public sealed record UpdatePractitionerRequestDto
{
    [Required(ErrorMessage = "Укажите имя")]
    [StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите фамилию")]
    [StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "")]
    [Phone]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите специальность")]
    [StringLength(150, MinimumLength = 2)]
    public string Speciality { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите место работы")]
    [StringLength(255, MinimumLength = 2)]
    public string PlaceOfWork { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите email")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public bool IsActive { get; set; }
}