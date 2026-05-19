using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Application.Requests.Dtos;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Entities;
using SponsorshipApp.Domain.Enums;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Requests.Common;

internal static class RequestHelpers
{
    public static void RequirePermission(ICurrentUser user, string permission)
    {
        if (!user.HasPermission(permission))
            throw new ForbiddenException($"Missing required permission: {permission}");
    }

    public static async Task<User> RequireUser(IApplicationDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (!user.IsAuthenticated || user.UserId is null)
            throw new ForbiddenException("Not authenticated.");
        var entity = await db.Users
            .Include(u => u.Roles).ThenInclude(r => r.Role)
            .FirstOrDefaultAsync(u => u.Id == user.UserId, ct);
        return entity ?? throw new ForbiddenException("User not found.");
    }

    public static async Task<SponsorshipRequest> LoadWithDetails(IApplicationDbContext db, Guid id, CancellationToken ct)
    {
        var entity = await db.SponsorshipRequests
            .Include(r => r.Requestor)
            .Include(r => r.SponsorshipType)
            .Include(r => r.Manager)
            .Include(r => r.FinanceAdmin)
            .Include(r => r.History.OrderBy(h => h.CreatedAt))
            .FirstOrDefaultAsync(r => r.Id == id, ct);
        return entity ?? throw new NotFoundException("Sponsorship request not found.");
    }

    public static void AuthorizeView(ICurrentUser user, SponsorshipRequest entity)
    {
        if (!user.HasPermission(Permissions.Request.Read))
            throw new ForbiddenException("Missing permission: " + Permissions.Request.Read);
        if (user.HasRole(Roles.SystemAdmin)) return;
        if (entity.RequestorId == user.UserId) return;

        var canManagerAct = user.HasPermission(Permissions.Request.ManagerApprove)
                         || user.HasPermission(Permissions.Request.ManagerReject);
        var canFinanceAct = user.HasPermission(Permissions.Request.FinanceApprove)
                         || user.HasPermission(Permissions.Request.FinanceReject);

        if (canManagerAct &&
            (entity.Status == RequestStatus.PendingManagerApproval || entity.ManagerId == user.UserId))
            return;
        if (canFinanceAct &&
            (entity.Status == RequestStatus.PendingFinanceReview
             || entity.FinanceAdminId == user.UserId
             || entity.Status == RequestStatus.Approved
             || entity.Status == RequestStatus.Rejected))
            return;

        throw new ForbiddenException("You do not have access to this request.");
    }

    public static void AddHistory(
        IApplicationDbContext db, SponsorshipRequest entity, User actor,
        WorkflowAction action, RequestStatus from, RequestStatus to, string? remarks)
    {
        var actorRoles = actor.Roles
            .Where(r => r.Role is not null)
            .Select(r => r.Role!.Name)
            .ToList();

        db.ApprovalHistories.Add(new ApprovalHistory
        {
            SponsorshipRequestId = entity.Id,
            ActorId = actor.Id,
            ActorName = actor.FullName,
            ActorRoles = actorRoles.Count > 0 ? string.Join(", ", actorRoles) : "—",
            Action = action,
            FromStatus = from,
            ToStatus = to,
            Remarks = remarks
        });
    }

    public static RequestDetailDto MapDetail(SponsorshipRequest r) =>
        new(
            r.Id, r.Title, r.RequestorId, r.Requestor?.FullName ?? string.Empty,
            r.Department, r.SponsorshipTypeId, r.SponsorshipType?.Name ?? string.Empty,
            r.EventName, r.EventDate, r.RequestedAmount, r.Purpose,
            r.ExpectedBenefit, r.Remarks, r.SupportingDocumentUrl,
            r.Status, r.CreatedAt, r.SubmittedAt,
            r.Manager?.FullName, r.ManagerActionedAt, r.ManagerRemarks,
            r.FinanceAdmin?.FullName, r.FinanceActionedAt, r.FinanceRemarks,
            r.History.OrderBy(h => h.CreatedAt).Select(h =>
                new HistoryEntryDto(h.Id, h.ActorName, h.ActorRoles, h.Action,
                    h.FromStatus, h.ToStatus, h.Remarks, h.CreatedAt)));
}
