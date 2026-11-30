using Oekolariet.Domain.Aggregates.ExhibitionVersions;
using Oekolariet.Domain.Content;
using Oekolariet.Domain.Exceptions;

namespace Oekolariet.Domain.Aggregates.Exhibitions;

public sealed class Exhibition
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public bool IsArchived { get; private set; }
    public Guid? ActiveVersionId { get; private set; }
    public int LatestVersionNumber { get; private set; }

    private Exhibition() { } // Only for EF Core

    public static Exhibition Create(Guid id, string name, DateTime createdAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(DomainErrorMessages.IdRequired, nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(DomainErrorMessages.ExhibitionNameRequired, nameof(name));
        }

        return new Exhibition
        {
            Id = id,
            Name = name.Trim(),
            CreatedAt = createdAtUtc,
        };
    }

    public ExhibitionVersion Publish(ExhibitionContent content, string publishedBy, DateTime publishedAtUtc)
    {
        if (IsArchived)
        {
            throw new DomainConflictException(DomainErrorMessages.ArchivedExhibitionCannotBePublished);
        }

        LatestVersionNumber++;
        var version = ExhibitionVersion.Create(Id, LatestVersionNumber, content, publishedBy, publishedAtUtc);
        ActiveVersionId = version.Id;
        return version;
    }
}
