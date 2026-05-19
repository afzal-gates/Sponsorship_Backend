using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Common.Interfaces;

namespace SponsorshipApp.Application.Admin.Roles.Queries;

public record ListRolesQuery : IRequest<IEnumerable<RoleDto>>;

public class ListRolesQueryHandler : IRequestHandler<ListRolesQuery, IEnumerable<RoleDto>>
{
    private readonly IApplicationDbContext _db;
    public ListRolesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IEnumerable<RoleDto>> Handle(ListRolesQuery request, CancellationToken ct) =>
        await _db.Roles
            .Include(r => r.Permissions)
            .Include(r => r.Users)
            .OrderByDescending(r => r.IsSystemRole)
            .ThenBy(r => r.Name)
            .Select(r => new RoleDto(
                r.Id, r.Name, r.Description, r.IsSystemRole,
                r.Permissions.Select(p => p.Permission).ToList(),
                r.Users.Count,
                r.CreatedAt))
            .ToListAsync(ct);
}
