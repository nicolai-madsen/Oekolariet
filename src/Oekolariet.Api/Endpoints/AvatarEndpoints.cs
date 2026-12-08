using Microsoft.AspNetCore.Http.HttpResults;
using Oekolariet.Application.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Api.Endpoints;

internal static class AvatarEndpoints
{
    public static IEndpointRouteBuilder MapAvatarEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("/api/v1/avatars").WithTags("avatars");

        // Guests choose an avatar before starting a game.
        group.MapGet("/", GetActiveAvatarsAsync)
            .WithName("GetActiveAvatars")
            .AllowAnonymous();

        // The API's fallback policy requires the Editor role for this route.
        group.MapGet("/catalog", GetAvatarCatalogAsync)
            .WithName("GetAvatarCatalog")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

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
}
