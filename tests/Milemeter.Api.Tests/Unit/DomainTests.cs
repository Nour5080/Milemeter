using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Api.Tests.Unit;

public class DomainTests
{
    private static Car CarWithKm(int km) => new()
    {
        UserId = Guid.NewGuid(),
        Make = "Toyota",
        Model = "Corolla",
        Year = 2020,
        FuelType = FuelType.Petrol,
        Transmission = Transmission.Manual,
        CurrentKm = km,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow,
    };

    [Fact]
    public void Car_km_can_stay_or_go_up_not_down()
    {
        var car = CarWithKm(100);

        Assert.True(car.CanChangeKmTo(100));
        Assert.True(car.CanChangeKmTo(101));
        Assert.False(car.CanChangeKmTo(99));
    }

    [Fact]
    public void SetNewPassword_rotates_stamp_and_verifies()
    {
        var user = new User
        {
            Email = "user@example.com",
            PasswordHash = "old",
            CreatedAtUtc = DateTimeOffset.UtcNow,
            EmailVerified = false,
        };
        var oldStamp = user.SecurityStamp;

        user.SetNewPassword("new");

        Assert.Equal("new", user.PasswordHash);
        Assert.True(user.EmailVerified);
        Assert.NotEqual(oldStamp, user.SecurityStamp);
        Assert.Equal(32, user.SecurityStamp.Length);
    }
}
