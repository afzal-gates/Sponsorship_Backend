namespace SponsorshipApp.Domain.Enums;

public enum RequestStatus
{
    Draft = 1,
    PendingManagerApproval = 2,
    PendingFinanceReview = 3,
    Approved = 4,
    Rejected = 5,
    Cancelled = 6
}

public enum WorkflowAction
{
    Created = 1,
    Submitted = 2,
    ManagerApproved = 3,
    ManagerRejected = 4,
    FinanceApproved = 5,
    FinanceRejected = 6,
    Cancelled = 7,
    Updated = 8
}
