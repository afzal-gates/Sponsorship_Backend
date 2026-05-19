using MediatR;
using SponsorshipApp.Application.Admin.Users.Commands;
using SponsorshipApp.Application.Admin.Users.Queries;
using SponsorshipApp.Domain.Enums;

namespace SponsorshipApp.Api.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/users")
            .WithTags("Users")
            .RequireAuthorization(p => p.RequireRole(Roles.SystemAdmin));

        group.MapGet("/", async (ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListUsersQuery(), ct)));

        group.MapGet("/{id:guid}", async (Guid id, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetUserQuery(id), ct)));

        group.MapPost("/", async (CreateUserCommand cmd, ISender mediator, CancellationToken ct) =>
        {
            var created = await mediator.Send(cmd, ct);
            return Results.Created($"/api/v1/users/{created.Id}", created);
        });

        group.MapPut("/{id:guid}", async (Guid id, UpdateUserBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new UpdateUserCommand(id, body.FullName, body.Department, body.IsActive), ct)));

        group.MapPut("/{id:guid}/roles", async (Guid id, AssignRolesBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new AssignRolesCommand(id, body.RoleIds), ct)));

        return app;
    }

    public record UpdateUserBody(string FullName, string Department, bool IsActive);
    public record AssignRolesBody(IReadOnlyCollection<Guid> RoleIds);
}
