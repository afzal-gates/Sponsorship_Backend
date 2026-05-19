namespace SponsorshipApp.Domain.Enums;

/// <summary>
/// Identifiers for the four seeded built-in roles. Custom roles created by an admin
/// at runtime do NOT have a value here — they're identified by Role.Id / Role.Name only.
/// This enum exists so we can reference the seeded role names from code constants.
/// </summary>
public enum UserRole
{
    Requestor = 1,
    Manager = 2,
    FinanceAdmin = 3,
    SystemAdmin = 4
}

public static class Roles
{
    public const string Requestor = nameof(UserRole.Requestor);
    public const string Manager = nameof(UserRole.Manager);
    public const string FinanceAdmin = nameof(UserRole.FinanceAdmin);
    public const string SystemAdmin = nameof(UserRole.SystemAdmin);
}
