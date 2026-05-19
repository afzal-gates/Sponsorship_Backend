using MediatR;
using Microsoft.AspNetCore.Mvc;
using SponsorshipApp.Application.Admin.SponsorshipTypes.Commands;
using SponsorshipApp.Application.Admin.SponsorshipTypes.Queries;
using SponsorshipApp.Domain.Enums;

namespace SponsorshipApp.Api.Endpoints;

public static class SponsorshipTypeEndpoints
{
    public static IEndpointRouteBuilder MapSponsorshipTypeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/sponsorship-types")
            .WithTags("SponsorshipTypes")
            .RequireAuthorization();

        group.MapGet("/", async ([FromQuery] bool? includeInactive, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListSponsorshipTypesQuery(includeInactive ?? false), ct)));

        var admin = group.MapGroup("/").RequireAuthorization(p => p.RequireRole(Roles.SystemAdmin));

        admin.MapPost("/", async (CreateSponsorshipTypeCommand cmd, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(cmd, ct)));

        admin.MapPut("/{id:guid}", async (Guid id, UpdateSponsorshipTypeBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new UpdateSponsorshipTypeCommand(id, body.Name, body.Description, body.IsActive), ct)));

        admin.MapDelete("/{id:guid}", async (Guid id, ISender mediator, CancellationToken ct) =>
        {
            await mediator.Send(new DeleteSponsorshipTypeCommand(id), ct);
            return Results.NoContent();
        });

        return app;
    }

    public record UpdateSponsorshipTypeBody(string Name, string? Description, bool IsActive);
}
