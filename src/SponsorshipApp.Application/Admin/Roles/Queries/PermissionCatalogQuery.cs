using MediatR;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Domain.Authorization;

namespace SponsorshipApp.Application.Admin.Roles.Queries;

public record PermissionCatalogQuery : IRequest<IEnumerable<PermissionCatalogItemDto>>;

public class PermissionCatalogQueryHandler : IRequestHandler<PermissionCatalogQuery, IEnumerable<PermissionCatalogItemDto>>
{
    public Task<IEnumerable<PermissionCatalogItemDto>> Handle(PermissionCatalogQuery request, CancellationToken ct) =>
        Task.FromResult<IEnumerable<PermissionCatalogItemDto>>(
            Permissions.All
                .Select(p => new PermissionCatalogItemDto(p.Feature, p.Key, p.HttpVerb, p.Description))
                .ToList());
}
