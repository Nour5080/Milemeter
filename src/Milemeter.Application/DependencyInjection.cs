using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Milemeter.Application.Accounts;
using Milemeter.Application.Auth;
using Milemeter.Application.Cars;
using Milemeter.Application.Catalog;
using Milemeter.Application.Km;
using Milemeter.Application.Schedule;

namespace Milemeter.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OtpOptions>(configuration.GetSection("Otp"));
        services.AddScoped<OtpService>();
        services.AddScoped<AuthService>();
        services.AddScoped<AccountService>();
        services.AddScoped<CarService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<ScheduleService>();
        services.AddScoped<CarKmLoader>();
        services.AddScoped<FuelService>();
        return services;
    }
}
