using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.Roles.Queries;

public record GetRoleQuery(Guid Id) : IRequest<RoleDto>;

public class GetRoleQueryHandler : IRequestHandler<GetRoleQuery, RoleDto>
{
    private readonly IApplicationDbContext _db;
    public GetRoleQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<RoleDto> Handle(GetRoleQuery request, CancellationToken ct)
    {
        var r = await _db.Roles
            .Include(x => x.Permissions)
            .Include(x => x.Users)
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException("Role not found.");

        return new RoleDto(r.Id, r.Name, r.Description, r.IsSystemRole,
            r.Permissions.Select(p => p.Permission).ToList(),
            r.Users.Count, r.CreatedAt);
    }
}
