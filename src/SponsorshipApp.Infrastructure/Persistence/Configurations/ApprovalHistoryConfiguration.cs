using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SponsorshipApp.Domain.Entities;

namespace SponsorshipApp.Infrastructure.Persistence.Configurations;

public class ApprovalHistoryConfiguration : IEntityTypeConfiguration<ApprovalHistory>
{
    public void Configure(EntityTypeBuilder<ApprovalHistory> b)
    {
        b.ToTable("approval_history");
        b.HasKey(x => x.Id);
        b.Property(x => x.ActorName).IsRequired().HasMaxLength(200);
        b.Property(x => x.ActorRoles).IsRequired().HasMaxLength(500);
        b.Property(x => x.Remarks).HasMaxLength(2000);
        b.Property(x => x.Action).HasConversion<int>();
        b.Property(x => x.FromStatus).HasConversion<int>();
        b.Property(x => x.ToStatus).HasConversion<int>();

        b.HasOne(x => x.Actor)
            .WithMany()
            .HasForeignKey(x => x.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.SponsorshipRequestId);
    }
}
