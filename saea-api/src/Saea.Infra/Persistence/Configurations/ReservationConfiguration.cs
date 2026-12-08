using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Reservations.Entities;
using Saea.Domain.Users.Entities;

namespace Saea.Infra.Persistence.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations", table =>
            table.HasCheckConstraint("CK_Reservations_Resource",
                "([ResourceType] = 1 AND [RoomId] IS NOT NULL AND [DeskId] IS NULL) OR ([ResourceType] = 2 AND [DeskId] IS NOT NULL AND [RoomId] IS NULL)"));
        builder.HasKey(r => r.Id);

        builder.Property(r => r.ResourceType).HasConversion<int>();
        builder.Property(r => r.Status).HasConversion<int>();
        builder.Property(r => r.Notes).HasMaxLength(Reservation.MaxNotesLength);
        builder.Property(r => r.DecisionReason).HasMaxLength(Reservation.MaxReasonLength);
        builder.Ignore(r => r.ResourceId);

        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.OwnsOne(r => r.Period, period =>
        {
            period.Property(p => p.Start).HasColumnName("StartsAt");
            period.Property(p => p.End).HasColumnName("EndsAt");
            period.HasIndex(p => p.Start);
        });
        builder.Navigation(r => r.Period).IsRequired();

        builder.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.DecidedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Room>().WithMany().HasForeignKey(r => r.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Desk>().WithMany().HasForeignKey(r => r.DeskId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.RoomId, r.Status }).HasFilter("[RoomId] IS NOT NULL");
        builder.HasIndex(r => new { r.DeskId, r.Status }).HasFilter("[DeskId] IS NOT NULL");
        builder.HasIndex(r => new { r.UserId, r.Status });
    }
}
