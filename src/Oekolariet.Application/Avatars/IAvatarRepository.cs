using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Application.Avatars;

public interface IAvatarRepository
{
    // Returns the avatars available when a guest opens the avatar picker.
    Task<List<AvatarDto>> GetActiveAsync(CancellationToken ct);

    // Returns selected and deselected avatars that are still in the CMS catalog.
    Task<List<AvatarCatalogEntryDto>> GetCatalogAsync(CancellationToken ct);

    // Saved games can refer to avatars that have since been deselected or deleted.
    Task<List<AvatarDto>> GetByKeysAsync(
        IReadOnlyCollection<string> keys,
        CancellationToken ct);

    // The handler saves the new avatar through the unit of work.
    void Add(Avatar avatar);

    // Saves the full selection and any removals in a single transaction.
    Task UpdateCatalogAsync(
        IReadOnlySet<string> selectedKeys,
        IReadOnlySet<string> deletedKeys,
        CancellationToken ct);
}
