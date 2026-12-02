using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Application.Exhibitions;
using Oekolariet.Shared.Exhibitions;

namespace Oekolariet.Application.Drafts;

public sealed record PublishDraftHandler(
    IExhibitionRepository Exhibitions,
    IExhibitionVersionRepository Versions,
    IDraftRepository Drafts,
    IUnitOfWork UnitOfWork,
    TimeProvider Clock)
{
    public async Task<VersionSummaryDto> HandleAsync(Guid exhibitionId, string userEmail, CancellationToken ct)
    {
        var exhibition = await Exhibitions.GetByIdAsync(exhibitionId, ct);
        // Archived exhibitions cannot be published, so we treat them as non-existing/deleted.
        if (exhibition is null || exhibition.IsArchived)
        {
                throw new NotFoundException("Udstilling", exhibitionId);
        }

        var draft = await Drafts.GetByExhibitionIdAsync(exhibitionId, ct)
                ?? throw new NotFoundException("Kladde", exhibitionId);

        var version = exhibition.Publish(draft.Content, userEmail, Clock.GetUtcNow().UtcDateTime);

        Versions.Add(version);
        Drafts.Remove(draft);

        await UnitOfWork.SaveChangesAsync(ct);

        return new VersionSummaryDto(
            version.Id, version.VersionNumber, version.PublishedAt, version.PublishedBy, IsActive: true);


    }
}
