using System.ComponentModel.DataAnnotations;
using SponsorshipApp.Domain.Enums;

namespace SponsorshipApp.Application.Requests.Dtos;

public record CreateRequestDto(
    [Required, MaxLength(200)] string Title,
    [Required] Guid SponsorshipTypeId,
    [Required, MaxLength(200)] string EventName,
    [Required] DateTime EventDate,
    [Range(0.01, 100000000)] decimal RequestedAmount,
    [Required] string Purpose,
    string? ExpectedBenefit,
    string? Remarks,
    string? SupportingDocumentUrl
);

public record UpdateRequestDto(
    [Required, MaxLength(200)] string Title,
    [Required] Guid SponsorshipTypeId,
    [Required, MaxLength(200)] string EventName,
    [Required] DateTime EventDate,
    [Range(0.01, 100000000)] decimal RequestedAmount,
    [Required] string Purpose,
    string? ExpectedBenefit,
    string? Remarks,
    string? SupportingDocumentUrl
);

public record DecisionDto([MaxLength(1000)] string? Remarks);

public record PendingCountDto(int Total, int ManagerQueue, int FinanceQueue);

public record RequestListItemDto(
    Guid Id,
    string Title,
    string RequestorName,
    string Department,
    string SponsorshipType,
    string EventName,
    DateTime EventDate,
    decimal RequestedAmount,
    RequestStatus Status,
    DateTime CreatedAt,
    DateTime? SubmittedAt
);

public record RequestDetailDto(
    Guid Id,
    string Title,
    Guid RequestorId,
    string RequestorName,
    string Department,
    Guid SponsorshipTypeId,
    string SponsorshipTypeName,
    string EventName,
    DateTime EventDate,
    decimal RequestedAmount,
    string Purpose,
    string? ExpectedBenefit,
    string? Remarks,
    string? SupportingDocumentUrl,
    RequestStatus Status,
    DateTime CreatedAt,
    DateTime? SubmittedAt,
    string? ManagerName,
    DateTime? ManagerActionedAt,
    string? ManagerRemarks,
    string? FinanceAdminName,
    DateTime? FinanceActionedAt,
    string? FinanceRemarks,
    IEnumerable<HistoryEntryDto> History
);

public record HistoryEntryDto(
    Guid Id,
    string ActorName,
    string ActorRoles,
    WorkflowAction Action,
    RequestStatus FromStatus,
    RequestStatus ToStatus,
    string? Remarks,
    DateTime CreatedAt
);
