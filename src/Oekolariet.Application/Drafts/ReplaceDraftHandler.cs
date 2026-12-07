using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Shared.Drafts;

namespace Oekolariet.Application.Drafts;

public sealed class ReplaceDraftHandler(
    IDraftRepository drafts,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<DraftWithVersionDto> HandleAsync(Guid exhibitionId, DraftDto request, string userEmail, byte[] expectedRowVersion, CancellationToken ct)
    {
        var draft = await drafts.GetByExhibitionIdAsync(exhibitionId, ct);
        if (draft is null)
        {
            throw new NotFoundException("Kladde", exhibitionId);
        }

        drafts.SetExpectedRowVersion(draft, expectedRowVersion);

        // DTO to domain model conversion
        var content = request.ToContent();

        // userEmail comes from JWT, the time from the server clock, And NEVER from the client (request)
        draft.Replace(content, userEmail, clock.GetUtcNow().UtcDateTime);

        await unitOfWork.SaveChangesAsync(ct);

        return draft.ToResult();
    }
}
