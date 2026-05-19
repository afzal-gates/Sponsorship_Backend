using MediatR;
using Microsoft.AspNetCore.Mvc;
using SponsorshipApp.Application.Requests.Commands;
using SponsorshipApp.Application.Requests.Queries;
using SponsorshipApp.Domain.Authorization;
using SponsorshipApp.Domain.Enums;

namespace SponsorshipApp.Api.Endpoints;

public static class RequestEndpoints
{
    public static IEndpointRouteBuilder MapRequestEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/requests")
            .WithTags("Requests")
            .RequireAuthorization();

        group.MapGet("/", async (
                [FromQuery] RequestStatus? status,
                [FromQuery] bool? mine,
                ISender mediator,
                CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListRequestsQuery(status, mine ?? false), ct)))
            .RequireAuthorization(Permissions.Request.Read);

        group.MapGet("/pending-count", async (ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new PendingCountQuery(), ct)));

        group.MapGet("/{id:guid}", async (Guid id, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetRequestQuery(id), ct)))
            .RequireAuthorization(Permissions.Request.Read);

        group.MapPost("/", async (CreateDraftCommand cmd, ISender mediator, CancellationToken ct) =>
        {
            var created = await mediator.Send(cmd, ct);
            return Results.Created($"/api/v1/requests/{created.Id}", created);
        })
        .RequireAuthorization(Permissions.Request.Create);

        group.MapPut("/{id:guid}", async (Guid id, UpdateRequestBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(body.ToCommand(id), ct)))
            .RequireAuthorization(Permissions.Request.Update);

        group.MapPost("/{id:guid}/submit", async (Guid id, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new SubmitRequestCommand(id), ct)))
            .RequireAuthorization(Permissions.Request.Submit);

        group.MapPost("/{id:guid}/cancel", async (Guid id, DecisionBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new CancelRequestCommand(id, body.Remarks), ct)))
            .RequireAuthorization(Permissions.Request.Cancel);

        group.MapPost("/{id:guid}/manager/approve", async (Guid id, DecisionBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ManagerApproveCommand(id, body.Remarks), ct)))
            .RequireAuthorization(Permissions.Request.ManagerApprove);

        group.MapPost("/{id:guid}/manager/reject", async (Guid id, DecisionBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ManagerRejectCommand(id, body.Remarks), ct)))
            .RequireAuthorization(Permissions.Request.ManagerReject);

        group.MapPost("/{id:guid}/finance/approve", async (Guid id, DecisionBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new FinanceApproveCommand(id, body.Remarks), ct)))
            .RequireAuthorization(Permissions.Request.FinanceApprove);

        group.MapPost("/{id:guid}/finance/reject", async (Guid id, DecisionBody body, ISender mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new FinanceRejectCommand(id, body.Remarks), ct)))
            .RequireAuthorization(Permissions.Request.FinanceReject);

        return app;
    }

    // Bodies that omit the route-bound Id field; the endpoint stamps it on when building the command.
    public record UpdateRequestBody(
        string Title,
        Guid SponsorshipTypeId,
        string EventName,
        DateTime EventDate,
        decimal RequestedAmount,
        string Purpose,
        string? ExpectedBenefit,
        string? Remarks,
        string? SupportingDocumentUrl)
    {
        public UpdateDraftCommand ToCommand(Guid id) => new(
            id, Title, SponsorshipTypeId, EventName, EventDate, RequestedAmount,
            Purpose, ExpectedBenefit, Remarks, SupportingDocumentUrl);
    }

    public record DecisionBody(string? Remarks);
}
