using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Saea.Domain.Buildings;
using Saea.Domain.Buildings.Entities;

namespace Saea.Infra.Persistence.Configurations;

public class BuildingConfiguration : IEntityTypeConfiguration<Building>
{
    public void Configure(EntityTypeBuilder<Building> builder)
    {
        builder.ToTable("Buildings");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Code).HasMaxLength(20).IsRequired();
        builder.HasIndex(b => b.Code).IsUnique();
        builder.Property(b => b.Name).HasMaxLength(120).IsRequired();

        builder.HasMany(b => b.Floors).WithOne().HasForeignKey(f => f.BuildingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(b => b.OperatingHours).WithOne().HasForeignKey(o => o.BuildingId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class OperatingHoursConfiguration : IEntityTypeConfiguration<OperatingHours>
{
    public void Configure(EntityTypeBuilder<OperatingHours> builder)
    {
        builder.ToTable("OperatingHours");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.DayOfWeek).HasConversion<int>();
        builder.HasIndex(o => new { o.BuildingId, o.DayOfWeek }).IsUnique();
    }
}

public class FloorConfiguration : IEntityTypeConfiguration<Floor>
{
    public void Configure(EntityTypeBuilder<Floor> builder)
    {
        builder.ToTable("Floors");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Code).HasMaxLength(30).IsRequired();
        builder.HasIndex(f => new { f.BuildingId, f.Code }).IsUnique();
        builder.Property(f => f.Name).HasMaxLength(120).IsRequired();
        builder.Property(f => f.SvgKey).HasMaxLength(60);

        builder.HasMany(f => f.Rooms).WithOne().HasForeignKey(r => r.FloorId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    /// <summary>
    /// Para linhas inseridas sem código (como pela carga inicial), no mesmo formato de
    /// <see cref="CheckInCodes.New"/>.
    /// </summary>
    public const string NewCheckInCodeSql = "LOWER(REPLACE(CONVERT(char(36), NEWID()), '-', ''))";

    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.ExternalId).HasMaxLength(50).IsRequired();
        builder.HasIndex(r => r.ExternalId).IsUnique();
        builder.Property(r => r.Name).HasMaxLength(120).IsRequired();
        builder.Property(r => r.CheckInCode).HasMaxLength(CheckInCodes.Length).IsRequired().HasDefaultValueSql(NewCheckInCodeSql);
        builder.HasIndex(r => r.CheckInCode).IsUnique();

        builder.HasMany(r => r.Desks).WithOne().HasForeignKey(d => d.RoomId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class DeskConfiguration : IEntityTypeConfiguration<Desk>
{
    public void Configure(EntityTypeBuilder<Desk> builder)
    {
        builder.ToTable("Desks");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.ExternalId).HasMaxLength(50).IsRequired();
        builder.HasIndex(d => d.ExternalId).IsUnique();
        builder.Property(d => d.Name).HasMaxLength(120).IsRequired();
        builder.Property(d => d.CheckInCode).HasMaxLength(CheckInCodes.Length).IsRequired().HasDefaultValueSql(RoomConfiguration.NewCheckInCodeSql);
        builder.HasIndex(d => d.CheckInCode).IsUnique();
    }
}
