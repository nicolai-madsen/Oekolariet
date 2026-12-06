using Oekolariet.Domain.Aggregates.MediaFiles;
using Oekolariet.Domain.Media;

namespace Oekolariet.Infrastructure.Seeding;

internal static class SeedImageLoader //This class provides a method to load seed images from embedded resources, validate them, and create MediaFile objects representing the images.
{
    public static MediaFile Load(string imagePath, DateTime createdAtUtc)
    {
        using var stream = typeof(SeedImageLoader).Assembly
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
