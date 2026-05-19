using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Admin.Roles.Queries;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Entities;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.Roles.Commands;

public record UpdateRoleCommand(
    Guid Id,
    [property: Required, MaxLength(100)] string Name,
    [property: MaxLength(500)] string? Description,
    [property: Required] IReadOnlyCollection<string> Permissions
) : IRequest<RoleDto>;

public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, RoleDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public UpdateRoleCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<RoleDto> Handle(UpdateRoleCommand request, CancellationToken ct)
    {
        RoleValidation.EnsureKnown(request.Permissions);

        var role = await _db.Roles
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.Id == request.Id, ct)
            ?? throw new NotFoundException("Role not found.");

        if (!role.IsSystemRole)
        {
            var nameTaken = await _db.Roles
                .AnyAsync(r => r.Id != request.Id && r.Name.ToLower() == request.Name.ToLower(), ct);
            if (nameTaken) throw new DomainException("A role with this name already exists.");
            role.Name = request.Name.Trim();
            role.Description = request.Description;
        }

        var desired = request.Permissions.Distinct().ToHashSet();
        var toRemove = role.Permissions.Where(p => !desired.Contains(p.Permission)).ToList();
        var toAdd = desired
            .Except(role.Permissions.Select(p => p.Permission))
            .Select(p => new RolePermission { RoleId = role.Id, Permission = p });

        foreach (var rp in toRemove) _db.RolePermissions.Remove(rp);
        foreach (var rp in toAdd) _db.RolePermissions.Add(rp);

        role.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetRoleQuery(role.Id), ct);
    }
}
