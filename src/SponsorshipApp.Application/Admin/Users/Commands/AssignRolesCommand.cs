using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Admin.Users.Queries;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Entities;
using SponsorshipApp.Domain.Exceptions;
using DomainRoles = SponsorshipApp.Domain.Enums.Roles;

namespace SponsorshipApp.Application.Admin.Users.Commands;

public record AssignRolesCommand(
    Guid Id,
    [property: Required] IReadOnlyCollection<Guid> RoleIds
) : IRequest<UserDto>;

public class AssignRolesCommandHandler : IRequestHandler<AssignRolesCommand, UserDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IMediator _mediator;

    public AssignRolesCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IMediator mediator)
    {
        _db = db;
        _currentUser = currentUser;
        _mediator = mediator;
    }

    public async Task<UserDto> Handle(AssignRolesCommand request, CancellationToken ct)
    {
        var u = await _db.Users
            .Include(u => u.Roles).ThenInclude(r => r.Role)
            .FirstOrDefaultAsync(u => u.Id == request.Id, ct)
            ?? throw new NotFoundException("User not found.");

        var desiredRoleIds = request.RoleIds.Distinct().ToHashSet();
        var validRoles = await _db.Roles
            .Where(r => desiredRoleIds.Contains(r.Id))
            .ToListAsync(ct);
        if (validRoles.Count != desiredRoleIds.Count)
            throw new DomainException("One or more roles do not exist.");

        var systemAdminId = await _db.Roles
            .Where(r => r.Name == DomainRoles.SystemAdmin)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(ct);

        if (u.Id == _currentUser.UserId
            && systemAdminId.HasValue
            && u.Roles.Any(r => r.RoleId == systemAdminId.Value)
            && !desiredRoleIds.Contains(systemAdminId.Value))
        {
            throw new DomainException("You cannot remove your own SystemAdmin role.");
        }

        var existing = u.Roles.ToList();
        var toRemove = existing.Where(a => !desiredRoleIds.Contains(a.RoleId)).ToList();
        var toAdd = desiredRoleIds
            .Except(existing.Select(a => a.RoleId))
            .Select(rid => new UserRoleAssignment { UserId = u.Id, RoleId = rid });

        foreach (var a in toRemove) _db.UserRoles.Remove(a);
        foreach (var a in toAdd) _db.UserRoles.Add(a);

        u.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetUserQuery(request.Id), ct);
    }
}
