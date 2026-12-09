using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Application.Exhibitions;
using Oekolariet.Shared.Exhibitions;
using Oekolariet.Domain.Content;

namespace Oekolariet.Application.Drafts;

public sealed class PublishDraftHandler(
    IExhibitionRepository exhibitions,
    IExhibitionVersionRepository versions,
    IDraftRepository drafts,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<VersionSummaryDto> HandleAsync(Guid exhibitionId, string userEmail, byte[] expectedRowVersion, CancellationToken ct)
    {
        var exhibition = await exhibitions.GetByIdAsync(exhibitionId, ct);
        // Archived exhibitions cannot be published, so we treat them as non-existing/deleted.
        if (exhibition is null || exhibition.IsArchived)
        {
                throw new NotFoundException("Udstilling", exhibitionId);
        }

        var draft = await drafts.GetByExhibitionIdAsync(exhibitionId, ct)
            ?? throw new NotFoundException("Kladde", exhibitionId);

        drafts.SetExpectedRowVersion(draft, expectedRowVersion);

        var errors = draft.Content.Game.ValidateForPublish()
            .Concat(TileValidator.ValidateForPublish(draft.Content.Tiles))
            .ToList();
        if (errors.Count > 0)
        {
            throw new UnprocessableException(errors);
        }

        var version = exhibition.Publish(draft.Content, userEmail, clock.GetUtcNow().UtcDateTime);

        versions.Add(version);
        drafts.Remove(draft);

        await unitOfWork.SaveChangesAsync(ct);

        return new VersionSummaryDto(
            version.Id, version.VersionNumber, version.PublishedAt, version.PublishedBy, IsActive: true);
    }
}
