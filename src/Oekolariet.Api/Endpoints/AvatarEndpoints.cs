using Microsoft.AspNetCore.Http.HttpResults;
using Oekolariet.Application.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Api.Endpoints;

internal static class AvatarEndpoints
{
    public static IEndpointRouteBuilder MapAvatarEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapGet("/api/v1/avatars", GetCatalogAsync)
            .WithName("GetAvatarCatalog")
            .WithTags("avatars")
            .Produces(StatusCodes.Status401Unauthorized);

        return builder;
    }

    private static async Task<Ok<List<AvatarCatalogItemDto>>> GetCatalogAsync(
        GetAvatarCatalogHandler handler,
        CancellationToken ct)
    {
        var avatars = await handler.HandleAsync(ct);
        return TypedResults.Ok(avatars);
    }
}
