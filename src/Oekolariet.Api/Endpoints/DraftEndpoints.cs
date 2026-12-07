using Microsoft.AspNetCore.Http.HttpResults;
using Oekolariet.Shared.Exhibitions;
using Oekolariet.Application.Drafts;
using Oekolariet.Shared.Drafts;
using System.Security.Claims;

internal static class DraftEndpoints
{
    public static IEndpointRouteBuilder MapDraftEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("/api/v1/exhibitions/{exhibitionId:guid}/draft").WithTags("draft");

        group.MapPost("/", CreateDraftAsync)
            .WithName("CreateDraft")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/", GetDraftAsync)
            .WithName("GetDraft")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/", ReplaceDraftAsync)
            .WithName("ReplaceDraft")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/", DiscardDraftAsync)
            .WithName("DiscardDraft")
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Deliberate action endpoint, becuase publishing a draft is a state transition, not a resource creation or update.
        group.MapPost("/publish", PublishDraftAsync)
            .WithName("PublishDraft")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return builder;
    }

    // Creates a draft (editable copy) of an exhibition.
    // Only logged-in editors get here, and their email from the token is saved as UpdatedBy.
    private static async Task<Created<DraftDto>> CreateDraftAsync(
        Guid exhibitionId,
        CreateDraftHandler handler,
        ClaimsPrincipal user, // the logged-in editor, filled in by ASP.NET Core from the JWT
        CancellationToken ct)
    {
        // The email of the logged-in editor, from the JWT (see JwtAccessTokenGenerator)
        var userEmail = user.FindFirstValue(ClaimTypes.Email)
            ?? throw new InvalidOperationException("The token has no email.");

        var dto = await handler.HandleAsync(exhibitionId, userEmail, ct);

        return TypedResults.Created($"/api/v1/exhibitions/{exhibitionId}/draft", dto);
    }

    private static async Task<Ok<DraftDto>> GetDraftAsync(Guid exhibitionId, GetDraftHandler handler, CancellationToken ct)
    {
        var dto = await handler.HandleAsync(exhibitionId, ct);
        return TypedResults.Ok(dto);
    }

    // Replaces the the content of an existing draft with new content.
    // The body is the content, the editor comes from JWT.
    // TODO LATURR: If-Match/ETag for concurrency control (412/428 status codes) and to satisfy the almighty API specification.
    private static async Task<Ok<DraftDto>> ReplaceDraftAsync(
        Guid exhibitionId,
        DraftDto request, // from JSON body
        ReplaceDraftHandler handler,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        var userEmail = user.FindFirstValue(ClaimTypes.Email)
            ?? throw new InvalidOperationException("The token has no email attached");

        var dto = await handler.HandleAsync(exhibitionId, request, userEmail, ct);

        return TypedResults.Ok(dto);
    }

    private static async Task<NoContent> DiscardDraftAsync(
        Guid exhibitionId,
        DiscardDraftHandler handler,
        CancellationToken ct)
    {
        await handler.HandleAsync(exhibitionId, ct);
        return TypedResults.NoContent();
    }

    private static async Task<Created<VersionSummaryDto>> PublishDraftAsync(
        Guid exhibitionId,
        PublishDraftHandler handler,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        var userEmail = user.FindFirstValue(ClaimTypes.Email)
            ?? throw new InvalidOperationException("The token has no email attached");

        var dto = await handler.HandleAsync(exhibitionId, userEmail, ct);

        // 201 + Location header to the new version, as per the api spec.
        return TypedResults.Created($"/api/v1/exhibitions/{exhibitionId}/versions/{dto.VersionId}", dto);
    }
}
