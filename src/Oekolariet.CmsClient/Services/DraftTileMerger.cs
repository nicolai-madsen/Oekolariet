using Oekolariet.Shared.Exhibitions;

namespace Oekolariet.CmsClient.Services;

// Tile logic for the CMS editors
public static class DraftTileMerger
{
    // Takes the newest tiles from the server and puts in ONLY what this editor changed:
    // edited fields (compared with baseline), deleted tiles and new tiles. Other editors' changes are kept
    public static List<TileDto> Merge(
        IReadOnlyList<TileDto> latest,
        IReadOnlyList<TileDto> mine,
        IReadOnlyDictionary<string, TileDto> baseline,
        IReadOnlySet<string> deletedKeys)
    {
        var mineByKey = mine.ToDictionary(t => t.Key);
        var serverKeys = latest.Select(t => t.Key).ToHashSet();

        var merged = latest
            .Where(server => !deletedKeys.Contains(server.Key))
            .Select(server =>
            {
                if (!mineByKey.TryGetValue(server.Key, out var local)
                    || !baseline.TryGetValue(server.Key, out var original))
                {
                    return server;
                }

                return server with
                {
                    Title = local.Title != original.Title ? local.Title : server.Title,
                    Body = local.Body != original.Body ? local.Body : server.Body,
                    MediaId = local.MediaId != original.MediaId ? local.MediaId : server.MediaId,
                    VideoId = local.VideoId != original.VideoId ? local.VideoId : server.VideoId
                };
            })
            .ToList();

        // New tiles are not on the server yet
        merged.AddRange(mine.Where(t => !serverKeys.Contains(t.Key)));

        return RemoveOrphans(merged);
    }

    // A tile whose parent is gone would never be shown. Removes it and its children
    public static List<TileDto> RemoveOrphans(IReadOnlyList<TileDto> tiles)
    {
        var current = tiles.ToList();

        while (true)
        {
            var keys = current.Select(t => t.Key).ToHashSet();
            var kept = current.Where(t => t.ParentKey is null || keys.Contains(t.ParentKey)).ToList();

            if (kept.Count == current.Count)
            {
                return kept;

            }
            current = kept;


        }
    }

    // The tile's key and the keys of everything under it (children, grandchildren ...)
    public static HashSet<string> KeyWithDescendants(IReadOnlyList<TileDto> tiles, string key)
    {
        var found = new HashSet<string> { key };
        bool foundMore;

        do
        {
            foundMore = false;
            foreach (var tile in tiles)
            {
                if (tile.ParentKey is not null && found.Contains(tile.ParentKey) && found.Add(tile.Key))
                {
                    foundMore = true;

                }
            }
        } while (foundMore);

        return found;
    }
}
