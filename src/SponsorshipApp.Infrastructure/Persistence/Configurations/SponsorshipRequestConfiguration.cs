using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SponsorshipApp.Domain.Entities;

namespace SponsorshipApp.Infrastructure.Persistence.Configurations;

public class SponsorshipRequestConfiguration : IEntityTypeConfiguration<SponsorshipRequest>
{
    public void Configure(EntityTypeBuilder<SponsorshipRequest> b)
    {
        b.ToTable("sponsorship_requests");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).IsRequired().HasMaxLength(200);
        b.Property(x => x.Department).IsRequired().HasMaxLength(150);
        b.Property(x => x.EventName).IsRequired().HasMaxLength(200);
        b.Property(x => x.Purpose).IsRequired().HasMaxLength(2000);
        b.Property(x => x.ExpectedBenefit).HasMaxLength(2000);
        b.Property(x => x.Remarks).HasMaxLength(2000);
        b.Property(x => x.ManagerRemarks).HasMaxLength(2000);
        b.Property(x => x.FinanceRemarks).HasMaxLength(2000);
        b.Property(x => x.SupportingDocumentUrl).HasMaxLength(500);
        b.Property(x => x.RequestedAmount).HasPrecision(18, 2);
        b.Property(x => x.Status).HasConversion<int>();

        b.HasOne(x => x.Requestor)
            .WithMany(u => u.Requests)
            .HasForeignKey(x => x.RequestorId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Manager)
            .WithMany()
            .HasForeignKey(x => x.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.FinanceAdmin)
            .WithMany()
            .HasForeignKey(x => x.FinanceAdminId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.SponsorshipType)
            .WithMany()
            .HasForeignKey(x => x.SponsorshipTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.History)
            .WithOne(h => h.SponsorshipRequest)
            .HasForeignKey(h => h.SponsorshipRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.RequestorId);
    }
}
