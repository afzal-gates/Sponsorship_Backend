using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Application.Requests.Dtos;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Enums;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Requests.Queries;

public record ListRequestsQuery(RequestStatus? Status, bool MyOnly)
    : IRequest<IEnumerable<RequestListItemDto>>;

public class ListRequestsQueryHandler : IRequestHandler<ListRequestsQuery, IEnumerable<RequestListItemDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public ListRequestsQueryHandler(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IEnumerable<RequestListItemDto>> Handle(ListRequestsQuery request, CancellationToken ct)
    {
        if (!_user.IsAuthenticated)
            throw new ForbiddenException("Not authenticated.");

        var query = _db.SponsorshipRequests
            .Include(r => r.Requestor)
            .Include(r => r.SponsorshipType)
            .AsQueryable();

        var canManagerAct = _user.HasPermission(Permissions.Request.ManagerApprove)
                         || _user.HasPermission(Permissions.Request.ManagerReject);
        var canFinanceAct = _user.HasPermission(Permissions.Request.FinanceApprove)
                         || _user.HasPermission(Permissions.Request.FinanceReject);
        var isAdmin = _user.HasRole(Roles.SystemAdmin);

        if (request.MyOnly)
        {
            query = query.Where(r => r.RequestorId == _user.UserId);
        }
        else if (isAdmin)
        {
            // sees everything
        }
        else if (canManagerAct || canFinanceAct)
        {
            query = query.Where(r =>
                r.RequestorId == _user.UserId
                || (canManagerAct && (r.Status == RequestStatus.PendingManagerApproval || r.ManagerId == _user.UserId))
                || (canFinanceAct && (r.Status == RequestStatus.PendingFinanceReview
                                     || r.FinanceAdminId == _user.UserId
                                     || r.Status == RequestStatus.Approved
                                     || r.Status == RequestStatus.Rejected)));
        }
        else
        {
            query = query.Where(r => r.RequestorId == _user.UserId);
        }

        if (request.Status.HasValue)
            query = query.Where(r => r.Status == request.Status.Value);

        return await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new RequestListItemDto(
                r.Id, r.Title, r.Requestor!.FullName, r.Department,
                r.SponsorshipType!.Name, r.EventName, r.EventDate,
                r.RequestedAmount, r.Status, r.CreatedAt, r.SubmittedAt))
            .ToListAsync(ct);
    }
}
