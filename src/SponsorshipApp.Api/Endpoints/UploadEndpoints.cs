using MediatR;
using SponsorshipApp.Application.Uploads.Commands;
using SponsorshipApp.Application.Uploads.Dtos;
using SponsorshipApp.Application.Uploads.Queries;
using SponsorshipApp.Domain.Authorization;

namespace SponsorshipApp.Api.Endpoints;

public static class UploadEndpoints
{
    public static IEndpointRouteBuilder MapUploadEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/uploads")
            .WithTags("Uploads")
            .RequireAuthorization();

        group.MapPost("/", async (IFormFile file, ISender mediator, CancellationToken ct) =>
            {
                if (file is null || file.Length == 0)
                    return Results.BadRequest(new { error = "No file provided." });

                await using var stream = file.OpenReadStream();
                var result = await mediator.Send(
                    new UploadFileCommand(stream, file.FileName, file.ContentType, file.Length), ct);

                var url = $"/api/v1/uploads/{result.StorageKey}";
                return Results.Ok(result with { Url = url });
            })
            .DisableAntiforgery()
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<UploadResponseDto>();

        group.MapGet("/{storageKey}", async (string storageKey, ISender mediator, CancellationToken ct) =>
            {
                var file = await mediator.Send(new DownloadFileQuery(storageKey), ct);
                if (file is null) return Results.NotFound();
                return Results.File(file.Content, file.ContentType, file.OriginalFileName);
            })
            .RequireAuthorization(Permissions.Request.Read);

        group.MapGet("/{storageKey}/meta", async (string storageKey, ISender mediator, CancellationToken ct) =>
            {
                var meta = await mediator.Send(new GetFileMetadataQuery(storageKey), ct);
                return meta is null ? Results.NotFound() : Results.Ok(meta);
            })
            .RequireAuthorization(Permissions.Request.Read);

        return app;
    }
}
