using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Milemeter.Application.Abstractions;
using Milemeter.Infrastructure.Email;
using Milemeter.Infrastructure.Persistence;
using Milemeter.Infrastructure.Security;

namespace Milemeter.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        if (string.IsNullOrEmpty(configuration["Jwt:SigningKey"]))
            throw new InvalidOperationException("Jwt:SigningKey is not configured.");
        services.AddSingleton<IPasswordHasher, PasswordHasherAdapter>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();

        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(configuration.GetConnectionString("Default")));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICarRepository, CarRepository>();
        services.AddScoped<IOtpCodeRepository, OtpCodeRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ICarPartRepository, CarPartRepository>();
        services.AddScoped<IServiceRecordRepository, ServiceRecordRepository>();
        services.AddScoped<IFuelLogRepository, FuelLogRepository>();
        services.AddScoped<IOdometerResetRepository, OdometerResetRepository>();

        services.Configure<EmailOptions>(configuration.GetSection("Email"));
        services.AddSingleton<IOtpMailer, OtpMailer>();

        var emailPassword = configuration["Email:Password"];
        if (!string.IsNullOrEmpty(emailPassword))
        {
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }
        else if (environment.IsDevelopment() || environment.IsEnvironment("Testing"))
        {
            // Testing: the integration factory replaces this with a capturing sender.
            services.AddSingleton<IEmailSender, LogEmailSender>();
        }
        else
        {
            throw new InvalidOperationException("Email:Password is not configured. Set it with dotnet user-secrets or an environment variable.");
        }

        return services;
    }
}
