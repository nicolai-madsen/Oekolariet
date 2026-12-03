using Oekolariet.Domain.Exceptions;

namespace Oekolariet.Domain.Aggregates.MediaFiles;

// An uploaded image (PNG, JPEG or WebP), saved in the database.
// It is never changed: replacing an image means uploading a new MediaFile with a new Id,
// so older exhibition versions can still show the old image.
public sealed class MediaFile
{
    public Guid Id { get; private set; }
    public string ContentType { get; private set; } = string.Empty; // image/png, image/jpeg or image/webp
    public long SizeBytes { get; private set; }
    public byte[] Data { get; private set; } = Array.Empty<byte>(); // the image itself
    public DateTime CreatedAt { get; private set; }

    private MediaFile() { } // Only for EF Core

    // The file must already be checked with ImageFileValidator before it is created.
    public static MediaFile Create(Guid id, string contentType, byte[] data, DateTime createdAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(DomainErrorMessages.IdRequired, nameof(id));
        }

        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException(DomainErrorMessages.ContentTypeRequired, nameof(contentType));
        }

        if (data == null || data.Length == 0)
        {
            throw new ArgumentException(DomainErrorMessages.FileDataRequired, nameof(data));
        }

        return new MediaFile
        {
            Id = id,
            ContentType = contentType,
            SizeBytes = data.Length, // taken from the data, so it is always correct
            Data = data,
            CreatedAt = createdAtUtc,
        };
    }
}
