using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Admin.Roles.Queries;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Entities;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.Roles.Commands;

public record CreateRoleCommand(
    [property: Required, MaxLength(100)] string Name,
    [property: MaxLength(500)] string? Description,
    [property: Required] IReadOnlyCollection<string> Permissions
) : IRequest<RoleDto>;

public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, RoleDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public CreateRoleCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<RoleDto> Handle(CreateRoleCommand request, CancellationToken ct)
    {
        RoleValidation.EnsureKnown(request.Permissions);

        var nameTaken = await _db.Roles.AnyAsync(r => r.Name.ToLower() == request.Name.ToLower(), ct);
        if (nameTaken) throw new DomainException("A role with this name already exists.");

        var role = new Role
        {
            Name = request.Name.Trim(),
            Description = request.Description,
            IsSystemRole = false,
            Permissions = request.Permissions.Distinct()
                .Select(p => new RolePermission { Permission = p })
                .ToList()
        };
        _db.Roles.Add(role);
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetRoleQuery(role.Id), ct);
    }
}

internal static class RoleValidation
{
    public static void EnsureKnown(IEnumerable<string> permissions)
    {
        foreach (var p in permissions)
        {
            if (!Permissions.AllKeys.Contains(p))
                throw new DomainException($"Unknown permission: '{p}'.");
        }
    }
}
