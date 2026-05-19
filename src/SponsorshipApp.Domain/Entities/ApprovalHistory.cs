using SponsorshipApp.Domain.Common;
using SponsorshipApp.Domain.Enums;

namespace SponsorshipApp.Domain.Entities;

public class ApprovalHistory : Entity
{
    public Guid SponsorshipRequestId { get; set; }
    public SponsorshipRequest? SponsorshipRequest { get; set; }

    public Guid ActorId { get; set; }
    public User? Actor { get; set; }
    public string ActorName { get; set; } = string.Empty;

    /// <summary>
    /// Comma-separated list of role names the actor held at the time of the action.
    /// Stored as a string so it survives later role renames/deletions.
    /// </summary>
    public string ActorRoles { get; set; } = string.Empty;

    public WorkflowAction Action { get; set; }
    public RequestStatus FromStatus { get; set; }
    public RequestStatus ToStatus { get; set; }

    public string? Remarks { get; set; }
}
