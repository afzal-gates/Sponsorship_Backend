using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Application.Requests.Dtos;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Enums;

namespace SponsorshipApp.Application.Requests.Queries;

public record PendingCountQuery : IRequest<PendingCountDto>;

public class PendingCountQueryHandler : IRequestHandler<PendingCountQuery, PendingCountDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public PendingCountQueryHandler(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<PendingCountDto> Handle(PendingCountQuery request, CancellationToken ct)
    {
        if (!_user.IsAuthenticated)
            return new PendingCountDto(0, 0, 0);

        var canManagerAct = _user.HasPermission(Permissions.Request.ManagerApprove)
                         || _user.HasPermission(Permissions.Request.ManagerReject);
        var canFinanceAct = _user.HasPermission(Permissions.Request.FinanceApprove)
                         || _user.HasPermission(Permissions.Request.FinanceReject);

        var manager = canManagerAct
            ? await _db.SponsorshipRequests.CountAsync(r => r.Status == RequestStatus.PendingManagerApproval, ct)
            : 0;
        var finance = canFinanceAct
            ? await _db.SponsorshipRequests.CountAsync(r => r.Status == RequestStatus.PendingFinanceReview, ct)
            : 0;

        return new PendingCountDto(manager + finance, manager, finance);
    }
}
