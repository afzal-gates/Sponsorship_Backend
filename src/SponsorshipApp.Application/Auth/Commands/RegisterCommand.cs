using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Auth.Dtos;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Entities;
using SponsorshipApp.Domain.Enums;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Auth.Commands;

public record RegisterCommand(
    [property: Required, EmailAddress] string Email,
    [property: Required, MinLength(6)] string Password,
    [property: Required] string FullName,
    [property: Required] string Department
) : IRequest<AuthResponse>;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, AuthResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;

    public RegisterCommandHandler(IApplicationDbContext db, IPasswordHasher hasher, IJwtTokenService jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<AuthResponse> Handle(RegisterCommand request, CancellationToken ct)
    {
        var email = request.Email.ToLower();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new DomainException("An account with this email already exists.");

        var requestorRole = await _db.Roles
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.Name == Roles.Requestor, ct)
            ?? throw new DomainException("Default role not seeded. Contact administrator.");

        var user = new User
        {
            Email = email,
            FullName = request.FullName,
            Department = request.Department,
            PasswordHash = _hasher.Hash(request.Password),
            IsActive = true
        };
        _db.Users.Add(user);
        _db.UserRoles.Add(new UserRoleAssignment { UserId = user.Id, RoleId = requestorRole.Id });
        await _db.SaveChangesAsync(ct);

        var loaded = await _db.Users
            .Include(u => u.Roles).ThenInclude(r => r.Role).ThenInclude(r => r!.Permissions)
            .FirstAsync(u => u.Id == user.Id, ct);

        return AuthResponseBuilder.Build(loaded, _jwt);
    }
}
