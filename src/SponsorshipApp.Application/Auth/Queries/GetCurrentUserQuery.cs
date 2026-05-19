using MediatR;
using SponsorshipApp.Application.Common.Interfaces;

namespace SponsorshipApp.Application.Auth.Queries;

public record GetCurrentUserQuery : IRequest<CurrentUserDto?>;

public record CurrentUserDto(
    Guid? Id,
    string? Email,
    string? Name,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions
);

public class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, CurrentUserDto?>
{
    private readonly ICurrentUser _user;
    public GetCurrentUserQueryHandler(ICurrentUser user) => _user = user;

    public Task<CurrentUserDto?> Handle(GetCurrentUserQuery request, CancellationToken ct)
    {
        if (!_user.IsAuthenticated) return Task.FromResult<CurrentUserDto?>(null);
        return Task.FromResult<CurrentUserDto?>(new CurrentUserDto(
            _user.UserId, _user.Email, _user.FullName, _user.Roles, _user.Permissions));
    }
}
