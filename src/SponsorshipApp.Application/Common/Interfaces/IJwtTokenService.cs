namespace SponsorshipApp.Application.Common.Interfaces;

public interface IJwtTokenService
{
    string GenerateToken(Guid userId, string email, string fullName,
        IEnumerable<string> roleNames, IEnumerable<string> permissions);
    DateTime GetTokenExpiry();
}
