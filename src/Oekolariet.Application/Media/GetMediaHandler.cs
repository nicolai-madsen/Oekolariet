using Oekolariet.Application.Common.Errors;
using Oekolariet.Domain.Aggregates.MediaFiles;

namespace Oekolariet.Application.Media;

// Finds one image by id so the API can send the bytes (GET /media/{mediaId})
public sealed class GetMediaHandler(IMediaFileRepository mediaFiles)
{
    public async Task<MediaFile> HandleAsync(Guid id, CancellationToken ct)
    {
        var mediaFile = await mediaFiles.GetByIdAsync(id, ct);
        if (mediaFile is null)
        {
            throw new NotFoundException("Billede", id); // 404
        }
        return mediaFile;
    }
}
