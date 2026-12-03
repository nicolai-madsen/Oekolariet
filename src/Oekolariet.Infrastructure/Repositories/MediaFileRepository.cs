using Microsoft.EntityFrameworkCore;
using Oekolariet.Application.Media;
using Oekolariet.Domain.Aggregates.MediaFiles;

namespace Oekolariet.Infrastructure.Repositories;

internal sealed class MediaFileRepository(OekolarietDbContext db) : IMediaFileRepository
{
    public void Add(MediaFile mediaFile)
    {
        db.MediaFiles.Add(mediaFile);
    }

    // AsNoTracking: we only read the image, we never change it
    public Task<MediaFile?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return db.MediaFiles.AsNoTracking().FirstOrDefaultAsync(media => media.Id == id, ct);
    }
}
