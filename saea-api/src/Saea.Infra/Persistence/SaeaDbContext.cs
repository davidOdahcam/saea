using Microsoft.EntityFrameworkCore;
using Saea.Domain.Blocks.Entities;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Notifications.Entities;
using Saea.Domain.Reservations.Entities;
using Saea.Domain.Users.Entities;
using Saea.Infra.Persistence.Converters;

namespace Saea.Infra.Persistence;

public class SaeaDbContext(DbContextOptions<SaeaDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<OperatingHours> OperatingHours => Set<OperatingHours>();
    public DbSet<Floor> Floors => Set<Floor>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Desk> Desks => Set<Desk>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Block> Blocks => Set<Block>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SaeaDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
