using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Application.Exhibitions;
using Oekolariet.Domain.Aggregates.Drafts;
using Oekolariet.Domain.Content;
using Oekolariet.Shared.Drafts;

namespace Oekolariet.Application.Drafts;

public sealed class CreateDraftHandler(
    IExhibitionRepository exhibitions,
    IExhibitionVersionRepository versions,
    IDraftRepository drafts,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<DraftWithVersionDto> HandleAsync(Guid exhibitionId, string userEmail, CancellationToken ct)
    {
        // Find the exhibition (archived counts as deleted)
        var exhibition = await exhibitions.GetByIdAsync(exhibitionId, ct);
        if (exhibition is null || exhibition.IsArchived)
        {
            throw new NotFoundException("Udstilling", exhibitionId);
        }

        // Enforce "max one draft per exhibition" rule
        if (await drafts.GetByExhibitionIdAsync(exhibitionId, ct) is not null)
        {
            throw new ConflictException(ApplicationErrorMessages.DraftAlreadyExists);
        }

        // Make a copy of the active version, or empty
        var content = ExhibitionContent.Empty;
        Guid? basedOnVersionId = null;

        if (exhibition.ActiveVersionId is Guid activeVersionId)
        {
            var activeVersion = await versions.GetByIdAsync(activeVersionId, ct)
                ?? throw new InvalidOperationException(ApplicationErrorMessages.ActiveVersionMissing(activeVersionId));

            content = activeVersion.Content;
            basedOnVersionId = activeVersion.Id;
        }

        // Create and save the draft
        var draft = Draft.Create(exhibitionId, basedOnVersionId, content, userEmail, clock.GetUtcNow().UtcDateTime);
        drafts.Add(draft);
        await unitOfWork.SaveChangesAsync(ct);

        return draft.ToResult();
    }
}
