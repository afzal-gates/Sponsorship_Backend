using SponsorshipApp.Domain.Common;

namespace SponsorshipApp.Domain.Entities;

public class Role : Entity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// True for the four seeded roles (Requestor, Manager, FinanceAdmin, SystemAdmin).
    /// System roles cannot be deleted or renamed, but their permissions can be edited.
    /// </summary>
    public bool IsSystemRole { get; set; }

    public ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();
    public ICollection<UserRoleAssignment> Users { get; set; } = new List<UserRoleAssignment>();
}

public class RolePermission : Entity
{
    public Guid RoleId { get; set; }
    public Role? Role { get; set; }
    public string Permission { get; set; } = string.Empty;
}

public class UserRoleAssignment : Entity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public Guid RoleId { get; set; }
    public Role? Role { get; set; }
}
