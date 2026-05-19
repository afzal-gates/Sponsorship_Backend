using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.SponsorshipTypes.Commands;

public record DeleteSponsorshipTypeCommand(Guid Id) : IRequest<Unit>;

public class DeleteSponsorshipTypeCommandHandler : IRequestHandler<DeleteSponsorshipTypeCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    public DeleteSponsorshipTypeCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteSponsorshipTypeCommand request, CancellationToken ct)
    {
        var entity = await _db.SponsorshipTypes.FirstOrDefaultAsync(t => t.Id == request.Id, ct)
            ?? throw new NotFoundException("Sponsorship type not found.");

        var inUse = await _db.SponsorshipRequests.AnyAsync(r => r.SponsorshipTypeId == request.Id, ct);
        if (inUse)
        {
            entity.IsActive = false;
            entity.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            return Unit.Value;
        }

        _db.SponsorshipTypes.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
