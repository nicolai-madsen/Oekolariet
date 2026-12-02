using System.Text.Json;
using Oekolariet.Domain.Content;

namespace Oekolariet.Infrastructure.Seeding;

internal static class SortingItemSeed
{
    private sealed record CatalogEntry(string Name, string Category);

    public static IReadOnlyList<SortingItem> Load(IReadOnlyList<Category> categories)
    {
        using var stream = typeof(SortingItemSeed).Assembly
            .GetManifestResourceStream("sorting-items.json")
            ?? throw new InvalidOperationException("The sorting item catalog is missing.");

        var entries = JsonSerializer.Deserialize<List<CatalogEntry>>(
            stream, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException("The sorting item catalog could not be read.");

        var categoriesByName = categories.ToDictionary(category => category.Name);

        return entries.Select(entry => new SortingItem(
            Id: Guid.NewGuid(),
            Name: entry.Name,
            MediaId: null,
            CorrectCategoryId: categoriesByName[entry.Category].Id,
            Explanation: null
        )).ToList();
    }
}
