using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Users.Entities;

namespace Saea.Infra.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table =>
            table.HasCheckConstraint("CK_Users_ManagerBuilding",
                "([Role] = 2 AND [BuildingId] IS NOT NULL) OR ([Role] <> 2 AND [BuildingId] IS NULL)"));
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email).HasMaxLength(180).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.FullName).HasMaxLength(120).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
        builder.Property(u => u.Role).HasConversion<int>();

        builder.HasOne<Building>().WithMany().HasForeignKey(u => u.BuildingId).OnDelete(DeleteBehavior.Restrict);
    }
}
