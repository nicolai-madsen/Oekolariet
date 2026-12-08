using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Application.Media;
using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Application.Avatars;

public sealed class CreateAvatarHandler(
    IAvatarRepository avatars,
    IMediaFileRepository mediaFiles,
    IUnitOfWork unitOfWork)
{
    public async Task<AvatarCatalogEntryDto> HandleAsync(
        Guid mediaId,
        CancellationToken ct)
    {
        if (mediaId == Guid.Empty)
        {
            throw new ValidationException("Vælg et billede til avataren.");
        }

        // Only create an avatar if its uploaded image exists.
        var image = await mediaFiles.GetByIdAsync(mediaId, ct)
            ?? throw new NotFoundException("Billede", mediaId);

        var key = Guid.NewGuid().ToString("N");
        var avatar = Avatar.CreateForCatalog(key, $"/api/v1/media/{image.Id}");

        avatars.Add(avatar);
        await unitOfWork.SaveChangesAsync(ct);

        return new AvatarCatalogEntryDto(
            avatar.Key,
            avatar.ImageUrl,
            avatar.IsActive);
    }
}
