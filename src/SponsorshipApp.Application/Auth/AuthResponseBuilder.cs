using SponsorshipApp.Application.Auth.Dtos;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Entities;

namespace SponsorshipApp.Application.Auth;

internal static class AuthResponseBuilder
{
    public static AuthResponse Build(User user, IJwtTokenService jwt)
    {
        var roleNames = user.Roles
            .Where(r => r.Role is not null)
            .Select(r => r.Role!.Name)
            .Distinct()
            .ToList();

        var permissions = user.Roles
            .Where(r => r.Role is not null)
            .SelectMany(r => r.Role!.Permissions.Select(p => p.Permission))
            .Distinct()
            .ToList();

        var token = jwt.GenerateToken(user.Id, user.Email, user.FullName, roleNames, permissions);
        return new AuthResponse(token, jwt.GetTokenExpiry(),
            new UserSummary(user.Id, user.Email, user.FullName, user.Department, roleNames, permissions));
    }
}
