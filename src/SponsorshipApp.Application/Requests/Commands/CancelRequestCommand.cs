using System.ComponentModel.DataAnnotations;
using MediatR;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Application.Requests.Common;
using SponsorshipApp.Application.Requests.Dtos;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Enums;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Requests.Commands;

public record CancelRequestCommand(
    Guid Id,
    [property: MaxLength(1000)] string? Remarks
) : IRequest<RequestDetailDto>;

public class CancelRequestCommandHandler : IRequestHandler<CancelRequestCommand, RequestDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public CancelRequestCommandHandler(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<RequestDetailDto> Handle(CancelRequestCommand request, CancellationToken ct)
    {
        RequestHelpers.RequirePermission(_user, Permissions.Request.Cancel);
        var actor = await RequestHelpers.RequireUser(_db, _user, ct);
        var entity = await RequestHelpers.LoadWithDetails(_db, request.Id, ct);

        if (entity.RequestorId != actor.Id && !_user.HasRole(Roles.SystemAdmin))
            throw new ForbiddenException("Only the requestor can cancel this request.");
        if (entity.Status is RequestStatus.Approved or RequestStatus.Rejected or RequestStatus.Cancelled)
            throw new WorkflowException("Cannot cancel a finalised request.");

        var from = entity.Status;
        entity.Status = RequestStatus.Cancelled;
        entity.UpdatedAt = DateTime.UtcNow;

        RequestHelpers.AddHistory(_db, entity, actor, WorkflowAction.Cancelled, from, entity.Status, request.Remarks ?? "Cancelled by requestor");
        await _db.SaveChangesAsync(ct);

        var loaded = await RequestHelpers.LoadWithDetails(_db, request.Id, ct);
        return RequestHelpers.MapDetail(loaded);
    }
}
