using Oekolariet.Domain.Aggregates.Exhibitions;
using Oekolariet.Domain.Aggregates.ExhibitionVersions;

namespace Oekolariet.Application.Exhibitions;

public interface IExhibitionRepository
{
    Task<Exhibition?> GetByIdAsync(Guid id, CancellationToken ct);
    void Add(ExhibitionVersion version);)
}
