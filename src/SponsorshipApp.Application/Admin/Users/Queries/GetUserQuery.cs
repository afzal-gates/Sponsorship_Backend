using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Admin.Users.Common;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.Users.Queries;

public record GetUserQuery(Guid Id) : IRequest<UserDto>;

public class GetUserQueryHandler : IRequestHandler<GetUserQuery, UserDto>
{
    private readonly IApplicationDbContext _db;
    public GetUserQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<UserDto> Handle(GetUserQuery request, CancellationToken ct)
    {
        var u = await _db.Users
            .Include(u => u.Roles).ThenInclude(r => r.Role)
            .FirstOrDefaultAsync(u => u.Id == request.Id, ct)
            ?? throw new NotFoundException("User not found.");
        return UserMapper.Map(u);
    }
}
