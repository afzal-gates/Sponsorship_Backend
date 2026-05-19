using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.SponsorshipTypes.Commands;

public record UpdateSponsorshipTypeCommand(
    Guid Id,
    [property: Required, MaxLength(100)] string Name,
    [property: MaxLength(500)] string? Description,
    bool IsActive
) : IRequest<SponsorshipTypeDto>;

public class UpdateSponsorshipTypeCommandHandler : IRequestHandler<UpdateSponsorshipTypeCommand, SponsorshipTypeDto>
{
    private readonly IApplicationDbContext _db;
    public UpdateSponsorshipTypeCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<SponsorshipTypeDto> Handle(UpdateSponsorshipTypeCommand request, CancellationToken ct)
    {
        var entity = await _db.SponsorshipTypes.FirstOrDefaultAsync(t => t.Id == request.Id, ct)
            ?? throw new NotFoundException("Sponsorship type not found.");
        entity.Name = request.Name;
        entity.Description = request.Description;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new SponsorshipTypeDto(entity.Id, entity.Name, entity.Description, entity.IsActive);
    }
}
