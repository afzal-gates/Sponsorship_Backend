using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Admin.Users.Common;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.Users.Commands;

public record UpdateUserCommand(
    Guid Id,
    [property: Required] string FullName,
    [property: Required] string Department,
    bool IsActive
) : IRequest<UserDto>;

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, UserDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public UpdateUserCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<UserDto> Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var u = await _db.Users
            .Include(u => u.Roles).ThenInclude(r => r.Role)
            .FirstOrDefaultAsync(u => u.Id == request.Id, ct)
            ?? throw new NotFoundException("User not found.");

        u.FullName = request.FullName;
        u.Department = request.Department;
        u.IsActive = request.IsActive;
        u.UpdatedAt = DateTime.UtcNow;

        if (!request.IsActive && u.Id == _currentUser.UserId)
            throw new DomainException("You cannot deactivate your own account.");

        await _db.SaveChangesAsync(ct);
        return UserMapper.Map(u);
    }
}
