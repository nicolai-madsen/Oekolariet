using Microsoft.EntityFrameworkCore;
using Oekolariet.Application.Drafts;
using Oekolariet.Domain.Aggregates.Drafts;

namespace Oekolariet.Infrastructure.Repositories;

internal sealed class DraftRepository(OekolarietDbContext db) : IDraftRepository
{
    // No "AsNoTracking" here, because we want to update the draft after fetching it
    public Task<Draft?> GetByExhibitionIdAsync(Guid exhibitionId, CancellationToken ct)
    {
        return db.Drafts.FirstOrDefaultAsync(d => d.ExhibitionId == exhibitionId, ct);
    }

    public void Add(Draft draft)
    {
        db.Drafts.Add(draft);
    }

    // Tells EF Core which version the client saw. EF then generates:
    // UPDATE ___ WHERE ExhibitionId = @id AND RowVersion = @expected
    // PURELY FOR CONCURRENCY, NOT TO BE CONFUSED WITH DRAFT VERSIONS (ActiveVersion etc.)
    public void SetExpectedRowVersion(Draft draft, byte[] expectedRowVersion)
    {
        db.Entry(draft).Property(d => d.RowVersion).OriginalValue = expectedRowVersion;
    }

    public void Remove(Draft draft)
    {
        db.Drafts.Remove(draft);
    }
}
