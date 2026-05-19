using SponsorshipApp.Domain.Common;
using SponsorshipApp.Domain.Enums;

namespace SponsorshipApp.Domain.Entities;

public class SponsorshipRequest : Entity
{
    public string Title { get; set; } = string.Empty;
    public Guid RequestorId { get; set; }
    public User? Requestor { get; set; }
    public string Department { get; set; } = string.Empty;

    public Guid SponsorshipTypeId { get; set; }
    public SponsorshipType? SponsorshipType { get; set; }

    public string EventName { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public decimal RequestedAmount { get; set; }
    public string Purpose { get; set; } = string.Empty;

    public string? ExpectedBenefit { get; set; }
    public string? Remarks { get; set; }
    public string? SupportingDocumentUrl { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Draft;

    public DateTime? SubmittedAt { get; set; }

    public Guid? ManagerId { get; set; }
    public User? Manager { get; set; }
    public DateTime? ManagerActionedAt { get; set; }
    public string? ManagerRemarks { get; set; }

    public Guid? FinanceAdminId { get; set; }
    public User? FinanceAdmin { get; set; }
    public DateTime? FinanceActionedAt { get; set; }
    public string? FinanceRemarks { get; set; }

    public ICollection<ApprovalHistory> History { get; set; } = new List<ApprovalHistory>();
}
