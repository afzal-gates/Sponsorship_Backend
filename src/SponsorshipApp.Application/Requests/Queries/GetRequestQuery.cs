using MediatR;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Application.Requests.Common;
using SponsorshipApp.Application.Requests.Dtos;

namespace SponsorshipApp.Application.Requests.Queries;

public record GetRequestQuery(Guid Id) : IRequest<RequestDetailDto>;

public class GetRequestQueryHandler : IRequestHandler<GetRequestQuery, RequestDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public GetRequestQueryHandler(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<RequestDetailDto> Handle(GetRequestQuery request, CancellationToken ct)
    {
        var entity = await RequestHelpers.LoadWithDetails(_db, request.Id, ct);
        RequestHelpers.AuthorizeView(_user, entity);
        return RequestHelpers.MapDetail(entity);
    }
}
