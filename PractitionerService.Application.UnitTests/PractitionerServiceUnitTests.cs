using NSubstitute;
using PractitionerService.Application.Interfaces;
using PractitionerService.Application.Models.Fhir;
using PractitionerService.Application.Models.Dto;
using PractitionerService.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace PractitionerService.Application.UnitTests;

public class PractitionerServiceUnitTests
{
    private readonly IPractitionerRepository _practitionerRepository = Substitute.For<IPractitionerRepository>();
    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();
    private readonly ILogger<Services.PractitionerService> _logger = Substitute.For<ILogger<Services.PractitionerService>>();
    private readonly IPractitionerService _practitionerService;

    public PractitionerServiceUnitTests()
    {
        _practitionerService = new Services.PractitionerService(_practitionerRepository, _cacheService, _logger);
    }

    [Fact]
    public async Task GetByIdAsync_WhenCached_ReturnsFromCacheAndDoesNotCallRepository()
    {
        // Arrange
        var id = Guid.NewGuid();
        var cachedFhir = new FhirPractitioner { Id = id.ToString(), Active = true };
        _cacheService.GetAsync<FhirPractitioner>($"practitioner:{id}", Arg.Any<CancellationToken>())
              .Returns(cachedFhir);

        // Act
        var result = await _practitionerService.GetByIdAsync(id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(id.ToString(), result.Id);
        await _practitionerRepository.DidNotReceiveWithAnyArgs().GetByIdAsync(default);
    }

    [Fact]
    public async Task GetByIdAsync_WhenCacheMiss_LoadsFromRepositoryAndSetsCache()
    {
        // Arrange
        var id = Guid.NewGuid();
        var entity = new Practitioner
        {
            Id = id,
            FirstName = "Иван",
            LastName = "Иванов",
            Speciality = "Хирург"
        };

        _cacheService.GetAsync<FhirPractitioner>($"practitioner:{id}", Arg.Any<CancellationToken>())
              .Returns((FhirPractitioner?)null);
        _practitionerRepository.GetByIdAsync(id, false, Arg.Any<CancellationToken>())
                   .Returns(entity);

        // Act
        var result = await _practitionerService.GetByIdAsync(id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Practitioner", result.ResourceType);
        Assert.Equal("Иванов", result.Name[0].Family);
        Assert.Contains("Иван", result.Name[0].Given);

        await _cacheService.Received(1).SetAsync(
            $"practitioner:{id}",
            Arg.Any<FhirPractitioner>(),
            Arg.Any<TimeSpan?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_WhenVersionMismatch_ReturnsPreconditionFailed()
    {
        // Arrange
        var id = Guid.NewGuid();
        var entity = new Practitioner { Id = id, Version = 2 };
        var dto = new UpdatePractitionerRequestDto
        {
            FirstName = "Иван",
            LastName = "Иванов",
            Phone = "+375441234567",
            Speciality = "Хирург",
            PlaceOfWork = "Больница",
            Email = "ivan.ivanov@mail.com",
            IsActive = true
        };

        _practitionerRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>()).Returns(entity);

        // Act 
        var result = await _practitionerService.UpdateAsync(id, dto, expectedVersion: 1);

        // Assert
        Assert.Equal(UpdateStatus.PreconditionFailed, result.Status);
        await _practitionerRepository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ImportFromEventAsync_WhenEventAlreadyExists_SkipsImportAndReturnsFalse()
    {
        // Arrange
        var importEvent = new PractitionerImportEventDto
        {
            SourceEventId = "evt-duplicate-1",
            FirstName = "Иван",
            LastName = "Иванов",
            Phone = "+375441234567",
            Speciality = "Хирург",
            PlaceOfWork = "Больница",
            Email = "ivan.ivanov@mail.com"
        };

        _practitionerRepository.ExistsBySourceEventIdAsync("evt-duplicate-1", Arg.Any<CancellationToken>())
                   .Returns(true);

        // Act
        var created = await _practitionerService.ImportFromBrokerEventAsync(importEvent, default);

        // Assert
        Assert.False(created);
        await _practitionerRepository.DidNotReceiveWithAnyArgs().AddAsync(default!);
    }
}
