using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Common.Interfaces;

namespace SponsorshipApp.Application.Admin.SponsorshipTypes.Queries;

public record ListSponsorshipTypesQuery(bool IncludeInactive) : IRequest<IEnumerable<SponsorshipTypeDto>>;

public class ListSponsorshipTypesQueryHandler : IRequestHandler<ListSponsorshipTypesQuery, IEnumerable<SponsorshipTypeDto>>
{
    private readonly IApplicationDbContext _db;
    public ListSponsorshipTypesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IEnumerable<SponsorshipTypeDto>> Handle(ListSponsorshipTypesQuery request, CancellationToken ct)
    {
        var query = _db.SponsorshipTypes.AsQueryable();
        if (!request.IncludeInactive) query = query.Where(t => t.IsActive);
        return await query
            .OrderBy(t => t.Name)
            .Select(t => new SponsorshipTypeDto(t.Id, t.Name, t.Description, t.IsActive))
            .ToListAsync(ct);
    }
}
