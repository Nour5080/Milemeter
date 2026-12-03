using Microsoft.EntityFrameworkCore;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.Property(u => u.Email).HasMaxLength(256);
            e.Property(u => u.SecurityStamp).HasMaxLength(32);
            e.HasIndex(u => u.Email).IsUnique();
            e.HasMany(u => u.Cars).WithOne(c => c.User).HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(u => u.Otps).WithOne(o => o.User).HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Car>(e =>
        {
            e.Property(c => c.Make).HasMaxLength(50);
            e.Property(c => c.Model).HasMaxLength(50);
            e.Property(c => c.FuelType).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.Transmission).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<OtpCode>(e =>
        {
            e.Property(o => o.Purpose).HasConversion<string>().HasMaxLength(20);
            e.Property(o => o.CodeHash).HasMaxLength(64);
            e.HasIndex(o => new { o.UserId, o.Purpose }).IsUnique();
        });
    }
}
