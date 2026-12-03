using PractitionerService.Application.Models.Dto;
using PractitionerService.Application.Models.Fhir;
using PractitionerService.Domain.Entities;

namespace PractitionerService.Application.Mappings;

public static class PractitionerMappings
{
    public static Practitioner ToEntity(this CreatePractitionerRequestDto dto) => new()
    {
        Id = Guid.NewGuid(),
        FirstName = dto.FirstName,
        LastName = dto.LastName,
        Phone = dto.Phone,
        Email = dto.Email,
        Speciality = dto.Speciality,
        PlaceOfWork = dto.PlaceOfWork,
        IsActive = dto.IsActive
    };

    public static void UpdateFrom(this Practitioner entity, UpdatePractitionerRequestDto dto)
    {
        entity.FirstName = dto.FirstName;
        entity.LastName = dto.LastName;
        entity.Phone = dto.Phone;
        entity.Email = dto.Email;
        entity.Speciality = dto.Speciality;
        entity.PlaceOfWork = dto.PlaceOfWork;
        entity.IsActive = dto.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.Version++;
    }

    public static FhirPractitioner ToFhir(this Practitioner p) => FhirPractitioner.FromEntity(p);
}