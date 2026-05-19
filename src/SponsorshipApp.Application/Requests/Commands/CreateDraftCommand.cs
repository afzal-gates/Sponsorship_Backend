using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Application.Requests.Common;
using SponsorshipApp.Application.Requests.Dtos;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Entities;
using SponsorshipApp.Domain.Enums;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Requests.Commands;

public record CreateDraftCommand(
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

public class CreateDraftCommandHandler : IRequestHandler<CreateDraftCommand, RequestDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public CreateDraftCommandHandler(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<RequestDetailDto> Handle(CreateDraftCommand request, CancellationToken ct)
    {
        RequestHelpers.RequirePermission(_user, Permissions.Request.Create);
        var actor = await RequestHelpers.RequireUser(_db, _user, ct);

        var typeExists = await _db.SponsorshipTypes.AnyAsync(t => t.Id == request.SponsorshipTypeId && t.IsActive, ct);
        if (!typeExists) throw new NotFoundException("Sponsorship type not found.");

        var entity = new SponsorshipRequest
        {
            Title = request.Title,
            RequestorId = actor.Id,
            Department = actor.Department,
            SponsorshipTypeId = request.SponsorshipTypeId,
            EventName = request.EventName,
            EventDate = DateTime.SpecifyKind(request.EventDate, DateTimeKind.Utc),
            RequestedAmount = request.RequestedAmount,
            Purpose = request.Purpose,
            ExpectedBenefit = request.ExpectedBenefit,
            Remarks = request.Remarks,
            SupportingDocumentUrl = request.SupportingDocumentUrl,
            Status = RequestStatus.Draft
        };

        RequestHelpers.AddHistory(_db, entity, actor, WorkflowAction.Created, RequestStatus.Draft, RequestStatus.Draft, "Draft created");
        _db.SponsorshipRequests.Add(entity);
        await _db.SaveChangesAsync(ct);

        var loaded = await RequestHelpers.LoadWithDetails(_db, entity.Id, ct);
        return RequestHelpers.MapDetail(loaded);
    }
}
