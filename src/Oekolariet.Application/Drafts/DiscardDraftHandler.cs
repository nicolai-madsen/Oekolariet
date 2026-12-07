using Oekolariet.Application.Common.Errors;

namespace Oekolariet.Application.Drafts;

public sealed class DiscardDraftHandler(IDraftRepository drafts)
{
    public async Task HandleAsync(Guid exhibitionId, CancellationToken ct)
    {
        var deletedRows = await drafts.DeleteByExhibitionIdAsync(exhibitionId, ct);

        if (deletedRows == 0)
        {
            throw new NotFoundException("Kladde", exhibitionId);
        }
    }
}
