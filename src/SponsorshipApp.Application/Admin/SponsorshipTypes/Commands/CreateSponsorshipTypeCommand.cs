using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SponsorshipApp.Application.Admin.Dtos;
using SponsorshipApp.Application.Common.Interfaces;
using SponsorshipApp.Domain.Entities;
using SponsorshipApp.Domain.Exceptions;

namespace SponsorshipApp.Application.Admin.SponsorshipTypes.Commands;

public record CreateSponsorshipTypeCommand(
    [property: Required, MaxLength(100)] string Name,
    [property: MaxLength(500)] string? Description
) : IRequest<SponsorshipTypeDto>;

public class CreateSponsorshipTypeCommandHandler : IRequestHandler<CreateSponsorshipTypeCommand, SponsorshipTypeDto>
{
    private readonly IApplicationDbContext _db;
    public CreateSponsorshipTypeCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<SponsorshipTypeDto> Handle(CreateSponsorshipTypeCommand request, CancellationToken ct)
    {
        var exists = await _db.SponsorshipTypes.AnyAsync(t => t.Name.ToLower() == request.Name.ToLower(), ct);
        if (exists) throw new DomainException("A sponsorship type with this name already exists.");

        var entity = new SponsorshipType { Name = request.Name, Description = request.Description, IsActive = true };
        _db.SponsorshipTypes.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new SponsorshipTypeDto(entity.Id, entity.Name, entity.Description, entity.IsActive);
    }
}
