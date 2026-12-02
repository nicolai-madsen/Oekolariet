using Oekolariet.Shared.Games;
using Oekolariet.Domain.Aggregates.Avatars;

namespace Oekolariet.Application.Avatars;

public interface IAvatarRepository
{
    Task<List<AvatarDto>> GetByKeysAsync(
        IReadOnlyCollection<string> keys,
        CancellationToken ct);

    Task<List<AvatarCatalogItemDto>> GetCatalogAsync(CancellationToken ct); // For the avatar catalog page.
    Task<List<Avatar>> GetAllForUpdateAsync(CancellationToken ct); // For the avatar update page.
}
