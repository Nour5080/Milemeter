using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Milemeter.Application.Accounts;
using Milemeter.Application.Auth;

namespace Milemeter.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OtpOptions>(configuration.GetSection("Otp"));
        services.AddScoped<OtpService>();
        services.AddScoped<AuthService>();
        services.AddScoped<AccountService>();
        return services;
    }
}
