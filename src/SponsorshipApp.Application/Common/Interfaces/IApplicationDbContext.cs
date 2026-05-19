using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Domain.Entities;

namespace SponsorshipApp.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<UserRoleAssignment> UserRoles { get; }
    DbSet<SponsorshipRequest> SponsorshipRequests { get; }
    DbSet<SponsorshipType> SponsorshipTypes { get; }
    DbSet<ApprovalHistory> ApprovalHistories { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
