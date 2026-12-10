using Microsoft.EntityFrameworkCore;
using Oekolariet.Application.Avatars;
using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Infrastructure.Repositories;

internal sealed class AvatarRepository(OekolarietDbContext db)
    : IAvatarRepository
{
    public Task<List<AvatarDto>> GetActiveAsync(
        CancellationToken ct)
    {
        return db.Avatars
            .Where(avatar => avatar.IsActive && !avatar.IsDeleted)
            .OrderBy(avatar => avatar.Key)
            .Select(avatar => new AvatarDto(
                avatar.Key,
                avatar.Name,
                avatar.ImageUrl))
            .ToListAsync(ct);
    }

    public Task<List<AvatarCatalogEntryDto>> GetCatalogAsync(
        CancellationToken ct)
    {
        // Selected avatars appear first in the CMS catalog.
        return db.Avatars
            .Where(avatar => !avatar.IsDeleted)
            .OrderByDescending(avatar => avatar.IsActive)
            .ThenBy(avatar => avatar.Key)
            .Select(avatar => new AvatarCatalogEntryDto(
                avatar.Key,
                avatar.ImageUrl,
                avatar.IsActive))
            .ToListAsync(ct);
    }

    public Task<AvatarCatalogEntryDto?> GetCatalogEntryAsync(
    string key,
    CancellationToken ct)
    {
        return db.Avatars
            .Where(avatar => avatar.Key == key && !avatar.IsDeleted)
            .Select(avatar => new AvatarCatalogEntryDto(
                avatar.Key,
                avatar.ImageUrl,
                avatar.IsActive))
            .FirstOrDefaultAsync(ct);
    }

    public Task<List<AvatarDto>> GetByKeysAsync(
        IReadOnlyCollection<string> keys,
        CancellationToken ct)
    {
        // Keep historical avatars available after removal.
        return db.Avatars
            .Where(avatar => keys.Contains(avatar.Key))
            .Select(avatar => new AvatarDto(
                avatar.Key,
                avatar.Name,
                avatar.ImageUrl))
            .ToListAsync(ct);
    }

    public Task<List<Avatar>> GetAllAsync(CancellationToken ct)
    {
        // Track entities so changes can be saved through the unit of work.
        return db.Avatars
            .AsTracking()
            .ToListAsync(ct);
    }

    public void Add(Avatar avatar)
    {
        db.Avatars.Add(avatar);
    }
}
