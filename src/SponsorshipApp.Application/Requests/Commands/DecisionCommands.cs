using System.ComponentModel.DataAnnotations;
using MediatR;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Application.Requests.Common;
using SponsorshipApp.Application.Requests.Dtos;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Enums;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Requests.Commands;

public record ManagerApproveCommand(Guid Id, [property: MaxLength(1000)] string? Remarks)
    : IRequest<RequestDetailDto>;

public record ManagerRejectCommand(Guid Id, [property: MaxLength(1000)] string? Remarks)
    : IRequest<RequestDetailDto>;

public record FinanceApproveCommand(Guid Id, [property: MaxLength(1000)] string? Remarks)
    : IRequest<RequestDetailDto>;

public record FinanceRejectCommand(Guid Id, [property: MaxLength(1000)] string? Remarks)
    : IRequest<RequestDetailDto>;

internal static class DecisionExecutor
{
    public static async Task<RequestDetailDto> Run(
        IApplicationDbContext db, ICurrentUser user,
        Guid id, string? remarks, string permission,
        RequestStatus requiredFrom, RequestStatus toStatus,
        WorkflowAction action, bool isManager,
        CancellationToken ct)
    {
        RequestHelpers.RequirePermission(user, permission);
        var actor = await RequestHelpers.RequireUser(db, user, ct);
        var entity = await RequestHelpers.LoadWithDetails(db, id, ct);

        if (entity.Status != requiredFrom)
            throw new WorkflowException($"Request is not in '{requiredFrom}' state.");

        var from = entity.Status;
        entity.Status = toStatus;
        entity.UpdatedAt = DateTime.UtcNow;

        if (isManager)
        {
            entity.ManagerId = actor.Id;
            entity.ManagerActionedAt = DateTime.UtcNow;
            entity.ManagerRemarks = remarks;
        }
        else
        {
            entity.FinanceAdminId = actor.Id;
            entity.FinanceActionedAt = DateTime.UtcNow;
            entity.FinanceRemarks = remarks;
        }

        RequestHelpers.AddHistory(db, entity, actor, action, from, toStatus, remarks);
        await db.SaveChangesAsync(ct);

        var loaded = await RequestHelpers.LoadWithDetails(db, id, ct);
        return RequestHelpers.MapDetail(loaded);
    }
}

public class ManagerApproveCommandHandler : IRequestHandler<ManagerApproveCommand, RequestDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    public ManagerApproveCommandHandler(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }
    public Task<RequestDetailDto> Handle(ManagerApproveCommand r, CancellationToken ct) =>
        DecisionExecutor.Run(_db, _user, r.Id, r.Remarks, Permissions.Request.ManagerApprove,
            RequestStatus.PendingManagerApproval, RequestStatus.PendingFinanceReview,
            WorkflowAction.ManagerApproved, isManager: true, ct);
}

public class ManagerRejectCommandHandler : IRequestHandler<ManagerRejectCommand, RequestDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    public ManagerRejectCommandHandler(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }
    public Task<RequestDetailDto> Handle(ManagerRejectCommand r, CancellationToken ct) =>
        DecisionExecutor.Run(_db, _user, r.Id, r.Remarks, Permissions.Request.ManagerReject,
            RequestStatus.PendingManagerApproval, RequestStatus.Rejected,
            WorkflowAction.ManagerRejected, isManager: true, ct);
}

public class FinanceApproveCommandHandler : IRequestHandler<FinanceApproveCommand, RequestDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    public FinanceApproveCommandHandler(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }
    public Task<RequestDetailDto> Handle(FinanceApproveCommand r, CancellationToken ct) =>
        DecisionExecutor.Run(_db, _user, r.Id, r.Remarks, Permissions.Request.FinanceApprove,
            RequestStatus.PendingFinanceReview, RequestStatus.Approved,
            WorkflowAction.FinanceApproved, isManager: false, ct);
}

public class FinanceRejectCommandHandler : IRequestHandler<FinanceRejectCommand, RequestDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    public FinanceRejectCommandHandler(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }
    public Task<RequestDetailDto> Handle(FinanceRejectCommand r, CancellationToken ct) =>
        DecisionExecutor.Run(_db, _user, r.Id, r.Remarks, Permissions.Request.FinanceReject,
            RequestStatus.PendingFinanceReview, RequestStatus.Rejected,
            WorkflowAction.FinanceRejected, isManager: false, ct);
}
