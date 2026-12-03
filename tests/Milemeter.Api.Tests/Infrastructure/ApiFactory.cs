using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Milemeter.Infrastructure.Persistence;
using Milemeter.Infrastructure.Email;
using Xunit;

namespace Milemeter.Api.Tests.Infrastructure;

public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public CapturingEmailSender Emails { get; } = new();

    public string ConnectionString { get; } =
        $"Server=(localdb)\\MSSQLLocalDB;Database=Milemeter_Test_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Jwt:SigningKey", "test-signing-key-0123456789abcdefghijklmnopqrstuvwxyz-ABCDEFGHIJ");
        builder.UseSetting("Otp:HashKey", "test-hash-key-0123456789abcdefghijklmnopqrstuvwxyz-ABCDEFGHIJKLMNO");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    public Task MakeAdminAsync(string email)
    {
        var normalized = Milemeter.Application.Common.Emails.Normalize(email);
        return WithDbAsync(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.Email == normalized);
            user.IsAdmin = true;
            await db.SaveChangesAsync();
        });
    }

    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> work)
    {
        using var scope = Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public async Task WithDbAsync(Func<AppDbContext, Task> work)
    {
        using var scope = Services.CreateScope();
        await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Safety: never migrate anything other than the throwaway test database.
        if (!db.Database.GetDbConnection().Database.StartsWith("Milemeter_Test_", StringComparison.Ordinal))
            throw new InvalidOperationException("Refusing to migrate a non-test database.");
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        using (var scope = Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }
}
