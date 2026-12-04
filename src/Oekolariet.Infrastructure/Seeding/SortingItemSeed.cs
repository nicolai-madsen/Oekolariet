using System.Text.Json;
using Oekolariet.Domain.Aggregates.MediaFiles;
using Oekolariet.Domain.Content;
using Oekolariet.Domain.Media;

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
            var image = LoadImage(entry.ImagePath, createdAtUtc);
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

    private static MediaFile LoadImage(string imagePath, DateTime createdAtUtc) //This method loads an image from the specified path, validates it, and returns a MediaFile object representing the image.
    {
        using var stream = typeof(SortingItemSeed).Assembly
            .GetManifestResourceStream(imagePath)
            ?? throw new InvalidOperationException($"Seed image was not found: {imagePath}");

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        var data = buffer.ToArray();

        var check = ImageFileValidator.Check(data, data.Length);
        if (check != ImageFileCheckResult.Allowed)
        {
            throw new InvalidOperationException($"Invalid seed image '{imagePath}': {check}.");
        }

        var contentType = ImageFileValidator.GetContentType(data)!;
        return MediaFile.Create(Guid.NewGuid(), contentType, data, createdAtUtc);
    }
}
