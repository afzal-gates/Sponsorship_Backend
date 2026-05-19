using System.ComponentModel.DataAnnotations;

namespace SponsorshipApp.Application.Admin.Dtos;

public record SponsorshipTypeDto(Guid Id, string Name, string? Description, bool IsActive);

public record CreateSponsorshipTypeDto(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string? Description
);

public record UpdateSponsorshipTypeDto(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string? Description,
    bool IsActive
);

public record UserDto(
    Guid Id,
    string Email,
    string FullName,
    string Department,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyCollection<RoleSummaryDto> Roles
);

public record UpdateUserDto(
    [Required] string FullName,
    [Required] string Department,
    bool IsActive
);

public record CreateUserDto(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required] string FullName,
    [Required] string Department,
    bool IsActive,
    IReadOnlyCollection<Guid>? RoleIds
);

public record AssignRolesDto(
    [Required] IReadOnlyCollection<Guid> RoleIds
);

public record RoleSummaryDto(Guid Id, string Name, bool IsSystemRole);

public record RoleDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsSystemRole,
    IReadOnlyCollection<string> Permissions,
    int UserCount,
    DateTime CreatedAt
);

public record CreateRoleDto(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string? Description,
    [Required] IReadOnlyCollection<string> Permissions
);

public record UpdateRoleDto(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string? Description,
    [Required] IReadOnlyCollection<string> Permissions
);

public record PermissionCatalogItemDto(string Feature, string Key, string HttpVerb, string Description);
