using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Domain.Aggregates.MediaFiles;
using Oekolariet.Domain.Media;
using Oekolariet.Shared.Media;

namespace Oekolariet.Application.Media;

// Checks an uploaded image, saves it and returns its MediaDto 
public sealed class UploadMediaHandler(
    IMediaFileRepository mediaFiles,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<MediaDto> HandleAsync(byte[] data, CancellationToken ct)
    {
        // Check size and type from the file content (never trust the browser)
        var check = ImageFileValidator.Check(data, data.Length);

        if (check == ImageFileCheckResult.Empty)
        {
            throw new ValidationException(ApplicationErrorMessages.FileEmpty); // 400
        }

        if (check == ImageFileCheckResult.TooLarge)
        {
            throw new FileTooLargeException(); // 413
        }

        if (check == ImageFileCheckResult.UnsupportedType)
        {
            throw new UnsupportedFileTypeException(); // 415
        }

        // The check said Allowed, so GetContentType always finds a type here
        var contentType = ImageFileValidator.GetContentType(data)!;

        // A new image always gets a new id. Old images are never replaced.
        var mediaFile = MediaFile.Create(Guid.NewGuid(), contentType, data, clock.GetUtcNow().UtcDateTime);
        mediaFiles.Add(mediaFile);
        await unitOfWork.SaveChangesAsync(ct);

        return new MediaDto(mediaFile.Id, mediaFile.ContentType, mediaFile.SizeBytes, $"/api/v1/media/{mediaFile.Id}");
    }
}
