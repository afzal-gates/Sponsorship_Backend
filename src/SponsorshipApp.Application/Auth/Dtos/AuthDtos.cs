using System.ComponentModel.DataAnnotations;

namespace SponsorshipApp.Application.Auth.Dtos;

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required] string FullName,
    [Required] string Department
);

public record AuthResponse(
    string Token,
    DateTime ExpiresAt,
    UserSummary User
);

public record UserSummary(
    Guid Id,
    string Email,
    string FullName,
    string Department,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions
);
