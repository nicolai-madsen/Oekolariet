using Microsoft.AspNetCore.Http.HttpResults;
using Oekolariet.Application.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Api.Endpoints;

internal static class AvatarEndpoints
{
    public static IEndpointRouteBuilder MapAvatarEndpoints(
        this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("/api/v1/avatars")
            .WithTags("avatars");

        // Guests choose an avatar before starting a game.
        group.MapGet("/", GetActiveAvatarsAsync)
            .WithName("GetActiveAvatars")
            .AllowAnonymous();

        // Catalog endpoints use the API's fallback policy requiring the Editor role.
        group.MapGet("/catalog", GetAvatarCatalogAsync)
            .WithName("GetAvatarCatalog")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/catalog/{key}", GetCatalogAvatarAsync)
            .WithName("GetCatalogAvatar")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/catalog", CreateAvatarAsync)
            .WithName("CreateCatalogAvatar")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/catalog", UpdateAvatarCatalogAsync)
            .WithName("UpdateAvatarCatalog")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return builder;
    }

    private static async Task<Ok<List<AvatarDto>>> GetActiveAvatarsAsync(
        IAvatarRepository avatars,
        CancellationToken ct)
    {
        var activeAvatars = await avatars.GetActiveAsync(ct);

        return TypedResults.Ok(activeAvatars);
    }

    private static async Task<Ok<List<AvatarCatalogEntryDto>>> GetAvatarCatalogAsync(
        IAvatarRepository avatars,
        CancellationToken ct)
    {
        var catalog = await avatars.GetCatalogAsync(ct);

        return TypedResults.Ok(catalog);
    }

    private static async Task<
        Results<Ok<AvatarCatalogEntryDto>, ProblemHttpResult>>
        GetCatalogAvatarAsync(
            string key,
            IAvatarRepository avatars,
            CancellationToken ct)
    {
        var avatar = await avatars.GetCatalogEntryAsync(key, ct);

        if (avatar is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Avataren findes ikke.");
        }

        return TypedResults.Ok(avatar);
    }

    private static async Task<CreatedAtRoute<AvatarCatalogEntryDto>>
        CreateAvatarAsync(
            CreateAvatarRequest request,
            CreateAvatarHandler handler,
            CancellationToken ct)
    {
        var avatar = await handler.HandleAsync(request.MediaId, ct);

        // Return the location of the newly created avatar.
        return TypedResults.CreatedAtRoute(
            avatar,
            "GetCatalogAvatar",
            new { key = avatar.Key });
    }

    private static async Task<NoContent> UpdateAvatarCatalogAsync(
        UpdateAvatarCatalogRequest request,
        UpdateAvatarCatalogHandler handler,
        CancellationToken ct)
    {
        await handler.HandleAsync(request, ct);

        return TypedResults.NoContent();
    }
}
