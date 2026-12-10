using Microsoft.EntityFrameworkCore;
using Oekolariet.Application.Avatars;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Infrastructure.Repositories;

internal sealed class AvatarRepository(OekolarietDbContext db) : IAvatarRepository
{
    public Task<List<AvatarDto>> GetActiveAsync(CancellationToken ct)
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

    public Task<List<AvatarCatalogEntryDto>> GetCatalogAsync(CancellationToken ct)
    {
        // Selected avatars appear first when the editor opens the catalog.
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

    public Task<List<AvatarDto>> GetByKeysAsync(
        IReadOnlyCollection<string> keys,
        CancellationToken ct)
    {
        // Keep historical avatars available even after removal from the catalog.
        return db.Avatars
            .Where(avatar => keys.Contains(avatar.Key))
            .Select(avatar => new AvatarDto(
                avatar.Key,
                avatar.Name,
                avatar.ImageUrl))
            .ToListAsync(ct);
    }

    public void Add(Avatar avatar)
    {
        db.Avatars.Add(avatar);
    }

    public async Task UpdateCatalogAsync(
        IReadOnlySet<string> selectedKeys,
        IReadOnlySet<string> deletedKeys,
        CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Serialize catalog saves until the entire selection has been committed.
        var catalog = await db.Avatars
            .FromSqlRaw("SELECT * FROM [Avatars] WITH (UPDLOCK, HOLDLOCK)")
            .AsTracking()
            .ToDictionaryAsync(avatar => avatar.Key, ct);

        foreach (var key in selectedKeys)
        {
            if (!catalog.TryGetValue(key, out var avatar) || avatar.IsDeleted)
            {
                throw new ConflictException(
                    "En valgt avatar findes ikke længere i kataloget. Genindlæs kataloget og vælg igen.");
            }
        }

        foreach (var key in deletedKeys)
        {
            if (!catalog.ContainsKey(key))
            {
                throw new ConflictException(
                    "En avatar til sletning findes ikke i kataloget. Genindlæs kataloget og prøv igen.");
            }
        }

        foreach (var avatar in catalog.Values)
        {
            // A repeated save may include an avatar that was already removed.
            if (avatar.IsDeleted)
            {
                continue;
            }

            if (deletedKeys.Contains(avatar.Key))
            {
                avatar.RemoveFromCatalog();
            }
            else
            {
                avatar.SetSelected(selectedKeys.Contains(avatar.Key));
            }
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
