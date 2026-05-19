using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Admin.Users.Common;
using SponsorshipApp.Application.Common.Interfaces;

namespace SponsorshipApp.Application.Admin.Users.Queries;

public record ListUsersQuery : IRequest<IEnumerable<UserDto>>;

public class ListUsersQueryHandler : IRequestHandler<ListUsersQuery, IEnumerable<UserDto>>
{
    private readonly IApplicationDbContext _db;
    public ListUsersQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IEnumerable<UserDto>> Handle(ListUsersQuery request, CancellationToken ct)
    {
        var users = await _db.Users
            .Include(u => u.Roles).ThenInclude(r => r.Role)
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);
        return users.Select(UserMapper.Map).ToList();
    }
}
