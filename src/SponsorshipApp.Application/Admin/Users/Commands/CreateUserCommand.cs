using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Admin.Users.Queries;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Entities;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.Users.Commands;

public record CreateUserCommand(
    [property: Required, EmailAddress] string Email,
    [property: Required, MinLength(6)] string Password,
    [property: Required] string FullName,
    [property: Required] string Department,
    bool IsActive,
    IReadOnlyCollection<Guid>? RoleIds
) : IRequest<UserDto>;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, UserDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IMediator _mediator;

    public CreateUserCommandHandler(IApplicationDbContext db, IPasswordHasher hasher, IMediator mediator)
    {
        _db = db;
        _hasher = hasher;
        _mediator = mediator;
    }

    public async Task<UserDto> Handle(CreateUserCommand request, CancellationToken ct)
    {
        var email = request.Email.ToLower();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new DomainException("An account with this email already exists.");

        var desiredRoleIds = (request.RoleIds ?? Array.Empty<Guid>()).Distinct().ToHashSet();
        if (desiredRoleIds.Count > 0)
        {
            var validCount = await _db.Roles.CountAsync(r => desiredRoleIds.Contains(r.Id), ct);
            if (validCount != desiredRoleIds.Count)
                throw new DomainException("One or more roles do not exist.");
        }

        var user = new User
        {
            Email = email,
            FullName = request.FullName,
            Department = request.Department,
            PasswordHash = _hasher.Hash(request.Password),
            IsActive = request.IsActive
        };
        _db.Users.Add(user);

        foreach (var roleId in desiredRoleIds)
            _db.UserRoles.Add(new UserRoleAssignment { UserId = user.Id, RoleId = roleId });

        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetUserQuery(user.Id), ct);
    }
}
