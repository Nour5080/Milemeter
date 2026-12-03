using Microsoft.Extensions.DependencyInjection;
using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;
using Xunit;

namespace Milemeter.Api.Tests.Integration;

public class PersistenceTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Duplicate_email_through_unit_of_work_throws_UniqueConstraintViolation()
    {
        var email = $"u{Guid.NewGuid():N}@test.local";

        using (var first = factory.Services.CreateScope())
        {
            first.ServiceProvider.GetRequiredService<IUserRepository>().Add(NewUser(email));
            await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);
        }

        using var second = factory.Services.CreateScope();
        second.ServiceProvider.GetRequiredService<IUserRepository>().Add(NewUser(email));

        await Assert.ThrowsAsync<UniqueConstraintViolationException>(() =>
            second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Car_repository_only_returns_owned_cars()
    {
        var userAId = Guid.NewGuid();
        var userBId = Guid.NewGuid();
        var carId = Guid.NewGuid();

        using (var write = factory.Services.CreateScope())
        {
            var users = write.ServiceProvider.GetRequiredService<IUserRepository>();
            var cars = write.ServiceProvider.GetRequiredService<ICarRepository>();
            var uow = write.ServiceProvider.GetRequiredService<IUnitOfWork>();

            users.Add(NewUser($"u{Guid.NewGuid():N}@test.local", userAId));
            users.Add(NewUser($"u{Guid.NewGuid():N}@test.local", userBId));
            cars.Add(new Car
            {
                Id = carId,
                UserId = userAId,
                Make = "Toyota",
                Model = "Corolla",
                Year = 2020,
                FuelType = FuelType.Petrol,
                Transmission = Transmission.Manual,
                EngineSizeCc = 1600,
                CurrentKm = 10000,
                CreatedAtUtc = factory.Clock.GetUtcNow(),
                UpdatedAtUtc = factory.Clock.GetUtcNow(),
            });
            await uow.SaveChangesAsync(CancellationToken.None);
        }

        using var read = factory.Services.CreateScope();
        var repo = read.ServiceProvider.GetRequiredService<ICarRepository>();

        Assert.Null(await repo.GetForUserAsync(userBId, carId, CancellationToken.None));
        Assert.Empty(await repo.ListForUserAsync(userBId, CancellationToken.None));
    }

    private User NewUser(string email, Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Email = email,
        PasswordHash = "hash",
        EmailVerified = false,
        CreatedAtUtc = factory.Clock.GetUtcNow(),
    };
}
