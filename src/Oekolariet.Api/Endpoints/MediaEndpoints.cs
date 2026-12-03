using Microsoft.AspNetCore.Http.HttpResults;
using Oekolariet.Application.Media;
using Oekolariet.Shared.Media;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Domain.Media;

namespace Oekolariet.Api.Endpoints;

internal static class MediaEndpoints
{
    public static IEndpointRouteBuilder MapMediaEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("/api/v1/media").WithTags("media");

        // Upload: only logged-in editors (default deny does this for us)
        group.MapPost("/", UploadMediaAsync)
            .WithName("UploadMedia")
            .DisableAntiforgery() // we use a JWT in the header, not cookies, so CSRF protection is not needed
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType);

        // Get the image: guests see the images too, so no login
        group.MapGet("/{mediaId:guid}", GetMediaAsync)
            .WithName("GetMedia")
            .AllowAnonymous()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return builder;
    }

    // The file comes from a form field called "file" (openapi.yaml)
    private static async Task<Created<MediaDto>> UploadMediaAsync(
        IFormFile file,
        UploadMediaHandler handler,
        CancellationToken ct)
    {

        // Stop a too big file before it is read into memory (the handler checks again)
        if (file.Length > ImageFileValidator.MaxSizeBytes)
        {
            throw new FileTooLargeException(); // 413
        }

        // Copy the uploaded file into a byte array, so the handler can check the bytes
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, ct);

        var dto = await handler.HandleAsync(stream.ToArray(), ct);

        return TypedResults.Created(dto.Url, dto); // 201 + Location header
    }

    // Sends the image itself (not JSON), e.g. for <RadzenImage Path="/api/v1/media/{id}">
    private static async Task<FileContentHttpResult> GetMediaAsync(
        Guid mediaId,
        GetMediaHandler handler,
        HttpContext context,
        CancellationToken ct)
    {
        var mediaFile = await handler.HandleAsync(mediaId, ct);

        // An image never changes (new image = new id), so the browser may keep it for a year
        context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";

        return TypedResults.File(mediaFile.Data, mediaFile.ContentType);
    }
}
