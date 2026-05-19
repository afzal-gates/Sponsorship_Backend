using System.ComponentModel.DataAnnotations;
using MediatR;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Application.Requests.Common;
using SponsorshipApp.Application.Requests.Dtos;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Enums;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Requests.Commands;

public record UpdateDraftCommand(
    Guid Id,
    [property: Required, MaxLength(200)] string Title,
    [property: Required] Guid SponsorshipTypeId,
    [property: Required, MaxLength(200)] string EventName,
    [property: Required] DateTime EventDate,
    [property: Range(0.01, 100000000)] decimal RequestedAmount,
    [property: Required] string Purpose,
    string? ExpectedBenefit,
    string? Remarks,
    string? SupportingDocumentUrl
) : IRequest<RequestDetailDto>;

public class UpdateDraftCommandHandler : IRequestHandler<UpdateDraftCommand, RequestDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public UpdateDraftCommandHandler(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<RequestDetailDto> Handle(UpdateDraftCommand request, CancellationToken ct)
    {
        RequestHelpers.RequirePermission(_user, Permissions.Request.Update);
        var actor = await RequestHelpers.RequireUser(_db, _user, ct);
        var entity = await RequestHelpers.LoadWithDetails(_db, request.Id, ct);

        if (entity.RequestorId != actor.Id && !_user.HasRole(Roles.SystemAdmin))
            throw new ForbiddenException("Only the requestor can edit this request.");
        if (entity.Status != RequestStatus.Draft)
            throw new WorkflowException("Only draft requests can be edited.");

        entity.Title = request.Title;
        entity.SponsorshipTypeId = request.SponsorshipTypeId;
        entity.EventName = request.EventName;
        entity.EventDate = DateTime.SpecifyKind(request.EventDate, DateTimeKind.Utc);
        entity.RequestedAmount = request.RequestedAmount;
        entity.Purpose = request.Purpose;
        entity.ExpectedBenefit = request.ExpectedBenefit;
        entity.Remarks = request.Remarks;
        entity.SupportingDocumentUrl = request.SupportingDocumentUrl;
        entity.UpdatedAt = DateTime.UtcNow;

        RequestHelpers.AddHistory(_db, entity, actor, WorkflowAction.Updated, RequestStatus.Draft, RequestStatus.Draft, "Draft updated");
        await _db.SaveChangesAsync(ct);

        var loaded = await RequestHelpers.LoadWithDetails(_db, request.Id, ct);
        return RequestHelpers.MapDetail(loaded);
    }
}
