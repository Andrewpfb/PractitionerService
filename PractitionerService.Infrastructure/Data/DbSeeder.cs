using Bogus;
using Microsoft.EntityFrameworkCore;
using PractitionerService.Domain.Entities;


namespace PractitionerService.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        await context.Database.MigrateAsync();

        if (await context.Practitioners.IgnoreQueryFilters().AnyAsync())
        {
            return;
        }

        var specialities = new[] { "Терапевт", "Хирург", "Стоматолог", "Офтальмолог", "Психолог", "Педиатр", "Кардиолог", "Оториноларинголог" };
        var clinics = new[] { "Городская больница №1", "Медицинский центр \"Рассвет\"", "Городская травматология", "Городской центр кардиохирургии", "Городская специализированная поликлиника" };

        var fakeProducer = new Faker<Practitioner>("ru")
        .RuleFor(p => p.Id, f => Guid.NewGuid())
        .RuleFor(p => p.FirstName, f => f.Name.FirstName())
        .RuleFor(p => p.LastName, f => f.Name.LastName())
        .RuleFor(p => p.Phone, f => f.Phone.PhoneNumber("+375 (##) ###-##-##"))
        .RuleFor(p => p.Email, (f, p) => f.Internet.Email(p.FirstName, p.LastName))
        .RuleFor(p => p.Speciality, f => f.PickRandom(specialities))
        .RuleFor(p => p.PlaceOfWork, f => f.PickRandom(clinics))
        .RuleFor(p => p.IsActive, f => f.Random.Bool(0.85F))
        .RuleFor(p => p.CreatedAt, f => DateTime.UtcNow);

        var practitioners = fakeProducer.Generate(50);

        await context.Practitioners.AddRangeAsync(practitioners);
        await context.SaveChangesAsync();
    }
}