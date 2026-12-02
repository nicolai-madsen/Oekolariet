using Oekolariet.Shared.Games;

namespace Oekolariet.Application.Avatars;

public sealed class GetAvatarCatalogHandler(IAvatarRepository avatars)
{
    public Task<List<AvatarCatalogItemDto>> HandleAsync(CancellationToken ct)
    {
        return avatars.GetCatalogAsync(ct);
    }
}
