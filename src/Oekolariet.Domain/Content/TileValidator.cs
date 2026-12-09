namespace Oekolariet.Domain.Content;

// Checks that the tile tree is valid before a draft is published 
public static class TileValidator
{
    public static IReadOnlyList<string> ValidateForPublish(IReadOnlyList<Tile> tiles)
    {
        ArgumentNullException.ThrowIfNull(tiles);

        var errors = new List<string>();

        var duplicateKeys = tiles
            .GroupBy(t => t.Key)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        foreach (var key in duplicateKeys)
        {
            errors.Add($"Der findes flere tiles med key '{key}'.");
        }

        var keys = tiles.Select(t => t.Key).ToHashSet();

        foreach (var tile in tiles.Where(t => t.ParentKey is not null && !keys.Contains(t.ParentKey)))
        {
            errors.Add($"'{DisplayName(tile)}' hører til noget, der ikke findes.");
        }

        return errors;
    }

    private static string DisplayName(Tile tile) =>
        string.IsNullOrWhiteSpace(tile.Title) ? tile.Key : tile.Title;
}
