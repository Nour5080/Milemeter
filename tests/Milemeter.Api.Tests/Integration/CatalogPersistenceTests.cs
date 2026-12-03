using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Abstractions;
using Milemeter.Application.Catalog;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;
using Xunit;

namespace Milemeter.Api.Tests.Integration;

public class CatalogPersistenceTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Replace_then_get_roundtrips_catalog()
    {
        var catalog = NewCatalog("oil");

        await ReplaceAsync(catalog);
        var loaded = await GetAsync();

        var part = Assert.Single(loaded.Parts);
        Assert.Equal("oil", part.Code);
        Assert.Equal("Engine oil", part.NameEn);
        Assert.True(part.Safety);

        var fact = Assert.Single(loaded.FactKeys);
        Assert.Equal("transmission_type", fact.Key);
        Assert.Equal("manual,automatic", fact.AllowedValues);
        Assert.Equal("manual", fact.ConservativeValue);

        var rule = Assert.Single(loaded.Rules);
        Assert.Equal("oil", rule.PartCode);
        Assert.Equal(FuelType.Petrol, rule.FuelType);
        Assert.Equal(10000, rule.IntervalKm);
        Assert.Equal(12, rule.IntervalMonths);
        Assert.Equal(ConditionKind.CarTransmission, rule.ConditionKind);
        Assert.Null(rule.ConditionKey);
        Assert.Equal("src:rule", rule.Source);

        var modelFact = Assert.Single(loaded.Facts);
        Assert.Equal("Toyota", modelFact.Make);
        Assert.Equal("Corolla", modelFact.Model);
        Assert.Equal(2015, modelFact.YearFrom);
        Assert.Equal(2020, modelFact.YearTo);
        Assert.Equal(1600, modelFact.EngineCc);
        Assert.Equal("timing", modelFact.Key);
        Assert.Equal("chain", modelFact.Value);
        Assert.Equal("src:fact", modelFact.Source);

        var over = Assert.Single(loaded.Overrides);
        Assert.Equal("oil", over.PartCode);
        Assert.Null(over.EngineCc);
        Assert.Equal(5000, over.IntervalKm);
        Assert.Null(over.IntervalMonths);
        Assert.Equal("src:override", over.Source);
    }

    [Fact]
    public async Task Replace_twice_keeps_only_second_catalog()
    {
        await ReplaceAsync(NewCatalog("oil"));
        await ReplaceAsync(NewCatalog("brake"));

        var loaded = await GetAsync();

        var part = Assert.Single(loaded.Parts);
        Assert.Equal("brake", part.Code);
        Assert.Equal("brake", Assert.Single(loaded.Rules).PartCode);
        Assert.Equal("brake", Assert.Single(loaded.Overrides).PartCode);
    }

    [Fact]
    public async Task Replace_keeps_car_parts_and_service_records()
    {
        var userId = Guid.NewGuid();
        var carId = Guid.NewGuid();
        await ReplaceAsync(NewCatalog("oil"));
        await factory.WithDbAsync(async db =>
        {
            db.Users.Add(NewUser(userId));
            db.Cars.Add(NewCar(carId, userId));
            db.CarParts.Add(new CarPart { CarId = carId, PartCode = "oil", LastChangedKm = 9000, Unknown = false });
            db.ServiceRecords.Add(new ServiceRecord
            {
                CarId = carId,
                PartCode = "oil",
                ChangedOn = new DateOnly(2026, 1, 10),
                Km = 9000,
                CreatedAtUtc = factory.Clock.GetUtcNow(),
            });
            await db.SaveChangesAsync();
        });

        await ReplaceAsync(NewCatalog("brake"));

        Assert.Equal(1, await factory.WithDbAsync(db => db.CarParts.CountAsync(p => p.CarId == carId)));
        Assert.Equal(1, await factory.WithDbAsync(db => db.ServiceRecords.CountAsync(s => s.CarId == carId)));
    }

    [Fact]
    public async Task Deleting_car_cascades_parts_and_services()
    {
        var userId = Guid.NewGuid();
        var carId = Guid.NewGuid();
        await factory.WithDbAsync(async db =>
        {
            db.Users.Add(NewUser(userId));
            db.Cars.Add(NewCar(carId, userId));
            db.CarParts.Add(new CarPart { CarId = carId, PartCode = "oil", Unknown = true });
            db.ServiceRecords.Add(new ServiceRecord
            {
                CarId = carId,
                PartCode = "oil",
                ChangedOn = new DateOnly(2026, 1, 10),
                Km = 9000,
                CreatedAtUtc = factory.Clock.GetUtcNow(),
            });
            await db.SaveChangesAsync();
        });

        await factory.WithDbAsync(async db =>
        {
            db.Cars.Remove(await db.Cars.SingleAsync(c => c.Id == carId));
            await db.SaveChangesAsync();
        });

        Assert.Equal(0, await factory.WithDbAsync(db => db.CarParts.CountAsync(p => p.CarId == carId)));
        Assert.Equal(0, await factory.WithDbAsync(db => db.ServiceRecords.CountAsync(s => s.CarId == carId)));
    }

    private async Task ReplaceAsync(CatalogSnapshot catalog)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ICatalogRepository>()
            .ReplaceAsync(catalog, CancellationToken.None);
    }

    private async Task<CatalogSnapshot> GetAsync()
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ICatalogRepository>()
            .GetAsync(CancellationToken.None);
    }

    private static CatalogSnapshot NewCatalog(string partCode) => new(
        Parts: [new Part { Code = partCode, NameAr = "زيت", NameEn = "Engine oil", Safety = true }],
        FactKeys: [new FactKey { Key = "transmission_type", AllowedValues = "manual,automatic", ConservativeValue = "manual" }],
        Rules:
        [
            new ScheduleRule
            {
                FuelType = FuelType.Petrol,
                PartCode = partCode,
                IntervalKm = 10000,
                IntervalMonths = 12,
                ConditionKind = ConditionKind.CarTransmission,
                Source = "src:rule",
            },
        ],
        Facts:
        [
            new ModelFact
            {
                Make = "Toyota",
                Model = "Corolla",
                YearFrom = 2015,
                YearTo = 2020,
                EngineCc = 1600,
                Key = "timing",
                Value = "chain",
                Source = "src:fact",
            },
        ],
        Overrides:
        [
            new ModelOverride
            {
                Make = "Toyota",
                Model = "Corolla",
                YearFrom = 2015,
                YearTo = 2020,
                EngineCc = null,
                PartCode = partCode,
                IntervalKm = 5000,
                IntervalMonths = null,
                Source = "src:override",
            },
        ]);

    private User NewUser(Guid id) => new()
    {
        Id = id,
        Email = $"u{Guid.NewGuid():N}@test.local",
        PasswordHash = "hash",
        CreatedAtUtc = factory.Clock.GetUtcNow(),
    };

    private Car NewCar(Guid id, Guid userId) => new()
    {
        Id = id,
        UserId = userId,
        Make = "Toyota",
        Model = "Corolla",
        Year = 2020,
        FuelType = FuelType.Petrol,
        Transmission = Transmission.Manual,
        CurrentKm = 10000,
        CreatedAtUtc = factory.Clock.GetUtcNow(),
        UpdatedAtUtc = factory.Clock.GetUtcNow(),
    };
}
