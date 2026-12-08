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

        return builder;
    }

    private static async Task<Ok<List<AvatarDto>>> GetActiveAvatarsAsync(
        IAvatarRepository avatars,
        CancellationToken ct)
    {
        var activeAvatars = await avatars.GetActiveAsync(ct);
        return TypedResults.Ok(activeAvatars);
    }
}
