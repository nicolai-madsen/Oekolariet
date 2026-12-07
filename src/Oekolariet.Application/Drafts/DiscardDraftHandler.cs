using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;

namespace Oekolariet.Application.Drafts;

public sealed class DiscardDraftHandler(IDraftRepository drafts, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(Guid exhibitionId, CancellationToken ct)
    {
        var draft = await drafts.GetByExhibitionIdAsync(exhibitionId, ct)
            ?? throw new NotFoundException("Kladde", exhibitionId);

        drafts.Remove(draft);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
