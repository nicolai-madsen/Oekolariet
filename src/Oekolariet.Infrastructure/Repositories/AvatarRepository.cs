using Microsoft.EntityFrameworkCore;
using Oekolariet.Application.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Infrastructure.Repositories;

internal sealed class AvatarRepository(OekolarietDbContext db) : IAvatarRepository
{
    public Task<List<AvatarDto>> GetByKeysAsync(
        IReadOnlyCollection<string> keys,
        CancellationToken ct)
    {
        // Past scores still show their avatar after it is deactivated in the CMS.
        return db.Avatars
            .Where(avatar => keys.Contains(avatar.Key))
            .Select(avatar => new AvatarDto(avatar.Key, avatar.Name, avatar.ImageUrl))
            .ToListAsync(ct);
    }
    public Task<List<AvatarCatalogItemDto>> GetCatalogAsync(CancellationToken ct) // Only active avatars are shown in the catalog.
    {
        return db.Avatars
            .OrderBy(avatar => avatar.Name)
            .Select(avatar => new AvatarCatalogItemDto(
                avatar.Key,
                avatar.Name,
                avatar.ImageUrl,
                avatar.IsActive))
            .ToListAsync(ct);
    }
}
