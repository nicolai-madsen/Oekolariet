using Microsoft.AspNetCore.Http.HttpResults;
using Oekolariet.Shared.Exhibitions;
using Oekolariet.Application.Drafts;
using Oekolariet.Shared.Drafts;
using System.Security.Claims;
using Oekolariet.Api.Endpoints;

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
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);

        group.MapDelete("/", DiscardDraftAsync)
            .WithName("DiscardDraft")
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Deliberate action endpoint, becuase publishing a draft is a state transition, not a resource creation or update.
        // Deliberate action endpoint, because publishing a draft is a state transition, not a resource creation or update.
        group.MapPost("/publish", PublishDraftAsync)
            .WithName("PublishDraft")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);

        return builder;
    }

    // Creates a draft (editable copy) of an exhibition.
    // Only logged-in editors get here, and their email from the token is saved as UpdatedBy.
    private static async Task<Created<DraftDto>> CreateDraftAsync(
        Guid exhibitionId,
        CreateDraftHandler handler,
        ClaimsPrincipal user, // the logged-in editor, filled in by ASP.NET Core from the JWT
        HttpResponse response,
        CancellationToken ct)
    {
        // The email of the logged-in editor, from the JWT (see JwtAccessTokenGenerator)
        var userEmail = user.FindFirstValue(ClaimTypes.Email)
            ?? throw new InvalidOperationException("The token has no email.");

        var result = await handler.HandleAsync(exhibitionId, userEmail, ct);

        response.Headers.ETag = ETags.From(result.RowVersion);
        return TypedResults.Created($"/api/v1/exhibitions/{exhibitionId}/draft", result.Draft);
    }

    // Includes ETag header as a way of catching concurrency issues (optimistic approach)
    private static async Task<Ok<DraftDto>> GetDraftAsync(
        Guid exhibitionId, GetDraftHandler handler, HttpResponse response, CancellationToken ct)
    {
        var result = await handler.HandleAsync(exhibitionId, ct);
        response.Headers.ETag = ETags.From(result.RowVersion);
        return TypedResults.Ok(result.Draft);
    }

    // The body is the content, the editor comes from JWT.
    // Sends ETag headers to keep track of RowVersions
    private static async Task<Results<Ok<DraftDto>, ProblemHttpResult>> ReplaceDraftAsync(
        Guid exhibitionId,
        DraftDto request, // from JSON body
        ReplaceDraftHandler handler,
        ClaimsPrincipal user,
        HttpRequest httpRequest,
        HttpResponse httpResponse,
        CancellationToken ct)
    {
        var ifMatch = httpRequest.Headers.IfMatch.ToString();
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status428PreconditionRequired,
                title: "If-Match mangler",
                detail: "Send ETag fra seneste GET i If-Match-headeren");
        }

        // A malformed ETag can never match a real version, that's a 412 Precond. failed. Same as the stale one, above.
        if (!ETags.TryParse(ifMatch, out var expectedRowVersion))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "Ugyldigt ETag");
        }

        var userEmail = user.FindFirstValue(ClaimTypes.Email)
            ?? throw new InvalidOperationException("The token has no email attached");

        var result = await handler.HandleAsync(exhibitionId, request, userEmail, expectedRowVersion, ct);

        httpResponse.Headers.ETag = ETags.From(result.RowVersion);
        return TypedResults.Ok(result.Draft);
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
    private static async Task<Results<Created<VersionSummaryDto>, ProblemHttpResult>> PublishDraftAsync(
        Guid exhibitionId,
        PublishDraftHandler handler,
        ClaimsPrincipal user,
        HttpRequest httpRequest,
        CancellationToken ct)
    {
        var ifMatch = httpRequest.Headers.IfMatch.ToString();
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status428PreconditionRequired,
                title: "If-Match mangler",
                detail: "Send ETag fra seneste GET i If-Match-headeren");
        }

        // A malformed ETag can never match a real version, that's a 412 Precond. failed. Same as the stale one, above.
        if (!ETags.TryParse(ifMatch, out var expectedRowVersion))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "Ugyldigt ETag");
        }

        var userEmail = user.FindFirstValue(ClaimTypes.Email)
            ?? throw new InvalidOperationException("The token has no email attached");

        var result = await handler.HandleAsync(exhibitionId, userEmail, expectedRowVersion, ct);

        // 201 + Location header to the new version, as per the api spec.
        return TypedResults.Created($"/api/v1/exhibitions/{exhibitionId}/versions/{result.VersionId}", result);
    }
}
