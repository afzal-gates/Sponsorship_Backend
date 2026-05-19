using MediatR;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Application.Requests.Common;
using SponsorshipApp.Application.Requests.Dtos;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Enums;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Requests.Commands;

public record SubmitRequestCommand(Guid Id) : IRequest<RequestDetailDto>;

public class SubmitRequestCommandHandler : IRequestHandler<SubmitRequestCommand, RequestDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public SubmitRequestCommandHandler(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<RequestDetailDto> Handle(SubmitRequestCommand request, CancellationToken ct)
    {
        RequestHelpers.RequirePermission(_user, Permissions.Request.Submit);
        var actor = await RequestHelpers.RequireUser(_db, _user, ct);
        var entity = await RequestHelpers.LoadWithDetails(_db, request.Id, ct);

        if (entity.RequestorId != actor.Id && !_user.HasRole(Roles.SystemAdmin))
            throw new ForbiddenException("Only the requestor can submit this request.");
        if (entity.Status != RequestStatus.Draft)
            throw new WorkflowException("Only draft requests can be submitted.");

        var from = entity.Status;
        entity.Status = RequestStatus.PendingManagerApproval;
        entity.SubmittedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;

        RequestHelpers.AddHistory(_db, entity, actor, WorkflowAction.Submitted, from, entity.Status, "Submitted for manager approval");
        await _db.SaveChangesAsync(ct);

        var loaded = await RequestHelpers.LoadWithDetails(_db, request.Id, ct);
        return RequestHelpers.MapDetail(loaded);
    }
}
