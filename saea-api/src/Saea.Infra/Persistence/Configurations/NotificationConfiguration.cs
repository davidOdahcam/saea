using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Saea.Domain.Notifications.Entities;
using Saea.Domain.Reservations.Entities;
using Saea.Domain.Users.Entities;

namespace Saea.Infra.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Type).HasConversion<int>();
        builder.Property(n => n.RecipientEmail).HasMaxLength(Notification.MaxEmailLength).IsRequired();
        builder.Property(n => n.RecipientName).HasMaxLength(Notification.MaxNameLength).IsRequired();
        builder.Property(n => n.Subject).HasMaxLength(Notification.MaxSubjectLength).IsRequired();
        builder.Property(n => n.Body).HasMaxLength(Notification.MaxBodyLength).IsRequired();
        builder.Property(n => n.HtmlBody).HasMaxLength(Notification.MaxHtmlBodyLength);
        builder.Property(n => n.LastError).HasMaxLength(Notification.MaxErrorLength);

        builder.HasIndex(n => new { n.ReservationId, n.Type }).IsUnique().HasFilter("[ReservationId] IS NOT NULL");
        builder.HasIndex(n => n.NextAttemptAt).HasFilter("[SentAt] IS NULL");

        builder.HasOne<User>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Reservation>().WithMany().HasForeignKey(n => n.ReservationId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
    }
}
