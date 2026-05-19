using SponsorshipApp.Domain.Common;

namespace SponsorshipApp.Domain.Entities;

public class SponsorshipType : Entity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
