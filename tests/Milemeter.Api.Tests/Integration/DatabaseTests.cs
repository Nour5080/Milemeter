using Microsoft.EntityFrameworkCore;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;
using Milemeter.Api.Tests.Infrastructure;
using Xunit;

namespace Milemeter.Api.Tests.Integration;

public class DatabaseTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Duplicate_email_is_rejected_by_unique_index()
    {
        var email = $"u{Guid.NewGuid():N}@test.local";
        await factory.WithDbAsync(async db =>
        {
            db.Users.Add(NewUser(email));
            await db.SaveChangesAsync();
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => factory.WithDbAsync(async db =>
        {
            db.Users.Add(NewUser(email));
            await db.SaveChangesAsync();
        }));
    }

    [Fact]
    public async Task Deleting_user_cascades_to_cars_and_otps()
    {
        var userId = Guid.NewGuid();
        await factory.WithDbAsync(async db =>
        {
            var user = NewUser($"u{Guid.NewGuid():N}@test.local");
            user.Id = userId;
            user.Cars.Add(new Car
            {
                UserId = userId,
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
            user.Otps.Add(new OtpCode
            {
                UserId = userId,
                Purpose = OtpPurpose.VerifyEmail,
                CodeHash = new string('a', 64),
                SentAtUtc = factory.Clock.GetUtcNow(),
                ExpiresAtUtc = factory.Clock.GetUtcNow().AddMinutes(10),
            });
            db.Users.Add(user);
            await db.SaveChangesAsync();
        });

        Assert.Equal(1, await factory.WithDbAsync(db => db.Cars.CountAsync(c => c.UserId == userId)));
        Assert.Equal(1, await factory.WithDbAsync(db => db.OtpCodes.CountAsync(o => o.UserId == userId)));

        await factory.WithDbAsync(async db =>
        {
            db.Users.Remove(await db.Users.SingleAsync(u => u.Id == userId));
            await db.SaveChangesAsync();
        });

        Assert.Equal(0, await factory.WithDbAsync(db => db.Cars.CountAsync(c => c.UserId == userId)));
        Assert.Equal(0, await factory.WithDbAsync(db => db.OtpCodes.CountAsync(o => o.UserId == userId)));
    }

    private User NewUser(string email) => new()
    {
        Email = email,
        PasswordHash = "hash",
        EmailVerified = false,
        CreatedAtUtc = factory.Clock.GetUtcNow(),
    };
}
