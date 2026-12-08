using Oekolariet.Domain.Aggregates.Drafts;

namespace Oekolariet.Application.Drafts;

/// <summary>
/// Provides operations for retrieving, adding, removing, and deleting exhibition drafts.
/// </summary>
/// <remarks>Implementations manage draft persistence associated with exhibitions.</remarks>
public interface IDraftRepository
{
    Task<Draft?> GetByExhibitionIdAsync(Guid exhibitionId, CancellationToken ct);
    void Add(Draft draft);
    void Remove(Draft draft);
    Task<int> DeleteByExhibitionIdAsync(Guid exhibitionId, CancellationToken ct);
}
