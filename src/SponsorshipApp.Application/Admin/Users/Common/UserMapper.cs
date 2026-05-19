using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Domain.Entities;

namespace SponsorshipApp.Application.Admin.Users.Common;

internal static class UserMapper
{
    public static UserDto Map(User u) => new(
        u.Id,
        u.Email,
        u.FullName,
        u.Department,
        u.IsActive,
        u.CreatedAt,
        u.Roles
            .Where(r => r.Role is not null)
            .Select(r => new RoleSummaryDto(r.Role!.Id, r.Role!.Name, r.Role!.IsSystemRole))
            .ToList());
}
