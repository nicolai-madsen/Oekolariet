using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Application.Avatars;

public interface IAvatarRepository
{
    // Returns the avatars available to guests.
    Task<List<AvatarDto>> GetActiveAsync(CancellationToken ct);

    // Returns the avatars available in the CMS catalog.
    Task<List<AvatarCatalogEntryDto>> GetCatalogAsync(
        CancellationToken ct);

    // Includes historical avatars used by saved games.
    Task<List<AvatarDto>> GetByKeysAsync(
        IReadOnlyCollection<string> keys,
        CancellationToken ct);

    // Returns a tracked catalog entry for the update use case.
    Task<List<Avatar>> GetAllAsync(CancellationToken ct);

    void Add(Avatar avatar);

    // Returns a single avatar from the CMS catalog.
    Task<AvatarCatalogEntryDto?> GetCatalogEntryAsync(
        string key,
        CancellationToken ct);
}
