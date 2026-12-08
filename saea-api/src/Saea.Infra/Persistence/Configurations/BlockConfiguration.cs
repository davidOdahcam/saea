using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Saea.Domain.Blocks.Entities;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Users.Entities;

namespace Saea.Infra.Persistence.Configurations;

public class BlockConfiguration : IEntityTypeConfiguration<Block>
{
    public void Configure(EntityTypeBuilder<Block> builder)
    {
        builder.ToTable("Blocks", table =>
            table.HasCheckConstraint("CK_Blocks_Target",
                "([TargetType] = 1 AND [BuildingId] IS NOT NULL AND [RoomId] IS NULL AND [DeskId] IS NULL) OR " +
                "([TargetType] = 2 AND [RoomId] IS NOT NULL AND [BuildingId] IS NULL AND [DeskId] IS NULL) OR " +
                "([TargetType] = 3 AND [DeskId] IS NOT NULL AND [BuildingId] IS NULL AND [RoomId] IS NULL)"));
        builder.HasKey(b => b.Id);

        builder.Property(b => b.TargetType).HasConversion<int>();
        builder.Property(b => b.Reason).HasMaxLength(Block.MaxReasonLength).IsRequired();
        builder.Ignore(b => b.TargetId);
        builder.Ignore(b => b.EffectiveEnd);

        builder.OwnsOne(b => b.Period, period =>
        {
            period.Property(p => p.Start).HasColumnName("StartsAt");
            period.Property(p => p.End).HasColumnName("EndsAt");
            period.HasIndex(p => p.Start);
        });
        builder.Navigation(b => b.Period).IsRequired();

        builder.HasOne<Building>().WithMany().HasForeignKey(b => b.BuildingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Room>().WithMany().HasForeignKey(b => b.RoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Desk>().WithMany().HasForeignKey(b => b.DeskId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(b => b.CreatedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(b => b.EndedById).OnDelete(DeleteBehavior.Restrict);
    }
}
