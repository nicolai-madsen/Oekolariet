using System.Text.Json;
using Oekolariet.Domain.Aggregates.MediaFiles;
using Oekolariet.Domain.Content;

namespace Oekolariet.Infrastructure.Seeding;

internal static class SortingItemSeed
{
    private sealed record CatalogEntry(string Name, string ImagePath, string Category);

    public static (IReadOnlyList<SortingItem> Items, IReadOnlyList<MediaFile> Images) Load( //This method loads sorting items and their associated images from a JSON catalog and returns them as lists of SortingItem and MediaFile objects.
        IReadOnlyList<Category> categories,
        DateTime createdAtUtc)
    {
        using var stream = typeof(SortingItemSeed).Assembly
            .GetManifestResourceStream("sorting-items.json")
            ?? throw new InvalidOperationException("The sorting item catalog is missing.");

        var entries = JsonSerializer.Deserialize<List<CatalogEntry>>(
            stream, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException("The sorting item catalog could not be read.");

        var categoriesByName = categories.ToDictionary(category => category.Name);
        var items = new List<SortingItem>();
        var images = new List<MediaFile>();

        foreach (var entry in entries)
        {
            var image = SeedImageLoader.Load(entry.ImagePath, createdAtUtc);
            images.Add(image);


            items.Add(new SortingItem(
                Id: Guid.NewGuid(),
                Name: entry.Name,
                MediaId: image.Id,
                CorrectCategoryId: categoriesByName[entry.Category].Id,
                Explanation: null));
        }

        return (items, images);
    }

}
