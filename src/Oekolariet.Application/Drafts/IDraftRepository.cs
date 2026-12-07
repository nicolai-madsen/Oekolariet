using Oekolariet.Domain.Aggregates.Drafts;

namespace Oekolariet.Application.Drafts;

public interface IDraftRepository
{
    Task<Draft?> GetByExhibitionIdAsync(Guid exhibitionId, CancellationToken ct);
    void Add(Draft draft);
    void SetExpectedRowVersion(Draft draft, byte[] expectedRowVersion);
    void Remove(Draft draft);
}
