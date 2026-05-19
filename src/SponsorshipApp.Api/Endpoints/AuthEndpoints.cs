using MediatR;
using SponsorshipApp.Application.Auth.Commands;
using SponsorshipApp.Application.Auth.Queries;

namespace SponsorshipApp.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Auth");

        group.MapPost("/login", async (LoginCommand cmd, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(cmd, ct)))
            .AllowAnonymous();

        group.MapPost("/register", async (RegisterCommand cmd, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(cmd, ct)))
            .AllowAnonymous();

        group.MapGet("/me", async (ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetCurrentUserQuery(), ct)))
            .RequireAuthorization();

        return app;
    }
}
