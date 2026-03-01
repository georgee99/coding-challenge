using GateAnalytics.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace GateAnalytics.Infrastructure.Persistence;

public sealed class GateAnalyticsDbContext : DbContext
{
    public GateAnalyticsDbContext(DbContextOptions<GateAnalyticsDbContext> options)
        : base(options) { }

    public DbSet<SensorEventEntity> SensorEvents => Set<SensorEventEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var b = modelBuilder.Entity<SensorEventEntity>();

        b.ToTable("SensorEvents");

        b.HasKey(x => x.Id);

        b.Property(x => x.Gate).IsRequired().HasMaxLength(100);

        b.Property(x => x.Type).IsRequired().HasMaxLength(20);

        b.Property(x => x.TimestampUtc)
            .IsRequired()
            .HasConversion(
                v => v.UtcDateTime,
                v => new DateTimeOffset(v, TimeSpan.Zero)
            );

        b.Property(x => x.NumberOfPeople).IsRequired();

        b.HasIndex(x => new
        {
            x.Gate,
            x.Type,
            x.TimestampUtc,
        });
    }
}
