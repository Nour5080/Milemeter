using Microsoft.EntityFrameworkCore;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<FactKey> FactKeys => Set<FactKey>();
    public DbSet<ScheduleRule> ScheduleRules => Set<ScheduleRule>();
    public DbSet<ModelFact> ModelFacts => Set<ModelFact>();
    public DbSet<ModelOverride> ModelOverrides => Set<ModelOverride>();
    public DbSet<CarPart> CarParts => Set<CarPart>();
    public DbSet<ServiceRecord> ServiceRecords => Set<ServiceRecord>();
    public DbSet<FuelLog> FuelLogs => Set<FuelLog>();
    public DbSet<OdometerReset> OdometerResets => Set<OdometerReset>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.Property(u => u.Email).HasMaxLength(256);
            e.Property(u => u.SecurityStamp).HasMaxLength(32);
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.IsAdmin).HasDefaultValue(false);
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

        modelBuilder.Entity<Part>(e =>
        {
            e.HasKey(p => p.Code);
            e.Property(p => p.Code).HasMaxLength(40);
            e.Property(p => p.NameAr).HasMaxLength(100);
            e.Property(p => p.NameEn).HasMaxLength(100);
        });

        modelBuilder.Entity<FactKey>(e =>
        {
            e.HasKey(f => f.Key);
            e.Property(f => f.Key).HasMaxLength(40);
            e.Property(f => f.AllowedValues).HasMaxLength(200);
            e.Property(f => f.ConservativeValue).HasMaxLength(40);
        });

        modelBuilder.Entity<ScheduleRule>(e =>
        {
            e.Property(r => r.FuelType).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.ConditionKind).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.PartCode).HasMaxLength(40);
            e.Property(r => r.ConditionKey).HasMaxLength(40);
            e.Property(r => r.ConditionValue).HasMaxLength(40);
            e.Property(r => r.Source).HasMaxLength(500);
        });

        modelBuilder.Entity<ModelFact>(e =>
        {
            e.Property(f => f.Make).HasMaxLength(50);
            e.Property(f => f.Model).HasMaxLength(50);
            e.Property(f => f.Key).HasMaxLength(40);
            e.Property(f => f.Value).HasMaxLength(40);
            e.Property(f => f.Source).HasMaxLength(500);
        });

        modelBuilder.Entity<ModelOverride>(e =>
        {
            e.Property(o => o.Make).HasMaxLength(50);
            e.Property(o => o.Model).HasMaxLength(50);
            e.Property(o => o.PartCode).HasMaxLength(40);
            e.Property(o => o.Source).HasMaxLength(500);
        });

        modelBuilder.Entity<CarPart>(e =>
        {
            e.HasKey(p => new { p.CarId, p.PartCode });
            e.Property(p => p.PartCode).HasMaxLength(40);
            e.HasOne<Car>().WithMany().HasForeignKey(p => p.CarId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ServiceRecord>(e =>
        {
            e.Property(s => s.PartCode).HasMaxLength(40);
            e.HasOne<Car>().WithMany().HasForeignKey(s => s.CarId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FuelLog>(e =>
        {
            e.Property(f => f.Liters).HasPrecision(6, 2);
            e.HasOne<Car>().WithMany().HasForeignKey(f => f.CarId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OdometerReset>(e =>
        {
            e.HasOne<Car>().WithMany().HasForeignKey(r => r.CarId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OtpCode>(e =>
        {
            e.Property(o => o.Purpose).HasConversion<string>().HasMaxLength(20);
            e.Property(o => o.CodeHash).HasMaxLength(64);
            e.HasIndex(o => new { o.UserId, o.Purpose }).IsUnique();
        });
    }
}
