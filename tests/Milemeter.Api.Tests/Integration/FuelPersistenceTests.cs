using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;
using Xunit;

namespace Milemeter.Api.Tests.Integration;

public class FuelPersistenceTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Fuel_logs_listed_in_date_then_creation_order()
    {
        var userId = Guid.NewGuid();
        var carId = Guid.NewGuid();
        var otherCarId = Guid.NewGuid();
        var t0 = factory.Clock.GetUtcNow();

        await factory.WithDbAsync(async db =>
        {
            db.Users.Add(NewUser(userId));
            db.Cars.Add(NewCar(carId, userId));
            db.Cars.Add(NewCar(otherCarId, userId));
            await db.SaveChangesAsync();
        });

        using (var scope = factory.Services.CreateScope())
        {
            var repo = scope.ServiceProvider.GetRequiredService<IFuelLogRepository>();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            // Added out of order: later date first, same date created later second.
            repo.Add(NewLog(carId, new DateOnly(2026, 2, 1), 10500, t0.AddMinutes(1)));
            repo.Add(NewLog(carId, new DateOnly(2026, 1, 5), 10100, t0.AddMinutes(3)));
            repo.Add(NewLog(carId, new DateOnly(2026, 1, 5), 10000, t0.AddMinutes(2)));
            repo.Add(NewLog(otherCarId, new DateOnly(2026, 1, 1), 1, t0));
            await uow.SaveChangesAsync(CancellationToken.None);
        }

        List<FuelLog> listed;
        using (var scope = factory.Services.CreateScope())
        {
            listed = await scope.ServiceProvider.GetRequiredService<IFuelLogRepository>()
                .ListForCarAsync(carId, CancellationToken.None);
        }

        Assert.Equal(3, listed.Count);
        Assert.Equal(new[] { 10000, 10100, 10500 }, listed.Select(l => l.TotalKm).ToArray());
        Assert.All(listed, l => Assert.Equal(carId, l.CarId));
    }

    [Fact]
    public async Task Liters_keep_two_decimals()
    {
        var userId = Guid.NewGuid();
        var carId = Guid.NewGuid();
        var logId = Guid.NewGuid();

        await factory.WithDbAsync(async db =>
        {
            db.Users.Add(NewUser(userId));
            db.Cars.Add(NewCar(carId, userId));
            db.FuelLogs.Add(new FuelLog
            {
                Id = logId,
                CarId = carId,
                Date = new DateOnly(2026, 3, 1),
                TotalKm = 12000,
                Liters = 12.35m,
                FullTank = true,
                CreatedAtUtc = factory.Clock.GetUtcNow(),
            });
            await db.SaveChangesAsync();
        });

        var liters = await factory.WithDbAsync(db =>
            db.FuelLogs.Where(f => f.Id == logId).Select(f => f.Liters).SingleAsync());

        Assert.Equal(12.35m, liters);
    }

    [Fact]
    public async Task Deleting_car_cascades_fuel_logs_and_resets()
    {
        var userId = Guid.NewGuid();
        var carId = Guid.NewGuid();

        await factory.WithDbAsync(async db =>
        {
            db.Users.Add(NewUser(userId));
            db.Cars.Add(NewCar(carId, userId));
            db.FuelLogs.Add(NewLog(carId, new DateOnly(2026, 1, 5), 10000, factory.Clock.GetUtcNow()));
            db.OdometerResets.Add(new OdometerReset
            {
                CarId = carId,
                Date = new DateOnly(2026, 1, 6),
                NewReading = 0,
                Offset = 10000,
                CreatedAtUtc = factory.Clock.GetUtcNow(),
            });
            await db.SaveChangesAsync();
        });

        await factory.WithDbAsync(async db =>
        {
            db.Cars.Remove(await db.Cars.SingleAsync(c => c.Id == carId));
            await db.SaveChangesAsync();
        });

        Assert.Equal(0, await factory.WithDbAsync(db => db.FuelLogs.CountAsync(f => f.CarId == carId)));
        Assert.Equal(0, await factory.WithDbAsync(db => db.OdometerResets.CountAsync(r => r.CarId == carId)));
    }

    private static FuelLog NewLog(Guid carId, DateOnly date, int totalKm, DateTimeOffset createdAtUtc) => new()
    {
        CarId = carId,
        Date = date,
        TotalKm = totalKm,
        Liters = 40.00m,
        FullTank = true,
        CreatedAtUtc = createdAtUtc,
    };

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
