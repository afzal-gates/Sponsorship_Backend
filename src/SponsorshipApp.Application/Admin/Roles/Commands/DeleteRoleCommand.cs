using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.Roles.Commands;

public record DeleteRoleCommand(Guid Id) : IRequest<Unit>;

public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    public DeleteRoleCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteRoleCommand request, CancellationToken ct)
    {
        var role = await _db.Roles
            .Include(r => r.Users)
            .FirstOrDefaultAsync(r => r.Id == request.Id, ct)
            ?? throw new NotFoundException("Role not found.");

        if (role.IsSystemRole)
            throw new DomainException("System roles cannot be deleted.");
        if (role.Users.Any())
            throw new DomainException(
                $"Cannot delete role: {role.Users.Count} user(s) are still assigned. Reassign them first.");

        _db.Roles.Remove(role);
        await _db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
