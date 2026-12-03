using Oekolariet.Domain.Aggregates.MediaFiles;

namespace Oekolariet.Application.Media;

// Saves and finds uploaded images. Application only knows this promise, Infrastructure does the work.
public interface IMediaFileRepository
{
    // Adds a new image. It is saved when IUnitOfWork.SaveChangesAsync is called.
    void Add(MediaFile mediaFile);

    // Returns the image with this id, or null if there is none
    Task<MediaFile?> GetByIdAsync(Guid id, CancellationToken ct);
}
