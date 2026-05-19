using MediatR;
using SponsorshipApp.Application.Admin.Roles.Commands;
using SponsorshipApp.Application.Admin.Roles.Queries;
using SponsorshipApp.Domain.Enums;

namespace SponsorshipApp.Api.Endpoints;

public static class RoleEndpoints
{
    public static IEndpointRouteBuilder MapRoleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/roles")
            .WithTags("Roles")
            .RequireAuthorization(p => p.RequireRole(Roles.SystemAdmin));

        group.MapGet("/", async (ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListRolesQuery(), ct)));

        group.MapGet("/{id:guid}", async (Guid id, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetRoleQuery(id), ct)));

        group.MapPost("/", async (CreateRoleCommand cmd, ISender mediator, CancellationToken ct) =>
        {
            var created = await mediator.Send(cmd, ct);
            return Results.Created($"/api/v1/roles/{created.Id}", created);
        });

        group.MapPut("/{id:guid}", async (Guid id, UpdateRoleBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new UpdateRoleCommand(id, body.Name, body.Description, body.Permissions), ct)));

        group.MapDelete("/{id:guid}", async (Guid id, ISender mediator, CancellationToken ct) =>
        {
            await mediator.Send(new DeleteRoleCommand(id), ct);
            return Results.NoContent();
        });

        group.MapGet("/permissions/catalog", async (ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new PermissionCatalogQuery(), ct)));

        return app;
    }

    public record UpdateRoleBody(string Name, string? Description, IReadOnlyCollection<string> Permissions);
}
