using Oekolariet.Domain.Content;
using Oekolariet.Domain.Exceptions;

namespace Oekolariet.Domain.Aggregates.Drafts;

public sealed class Draft
{
    public Guid ExhibitionId { get; private set; } // also PK, to limit to max 1 draft per exhibition
    public Guid? BasedOnVersionId { get; private set; }
    public ExhibitionContent Content { get; private set; } = null!;
    public DateTime UpdatedAt { get; private set; }
    public string UpdatedBy { get; private set; } = string.Empty;

    // Optimistic concurrency token. SQL server sets the new value on every update.
    // A save based on an outdated RowVersion fails instead of overwriting someone else's changes. 
    public byte[] RowVersion { get; private set; } = []; 

    private Draft() { }

    // Static, because method creates a new object
    public static Draft Create(Guid exhibitionId, Guid? basedOnVersionId, ExhibitionContent content, string updatedBy, DateTime updatedAtUtc)
    {
        if (exhibitionId == Guid.Empty)
        {
            throw new ArgumentException(DomainErrorMessages.ExhibitionIdRequired, nameof(exhibitionId));
        }

        ArgumentNullException.ThrowIfNull(content);

        if (string.IsNullOrWhiteSpace(updatedBy))
        {
            throw new ArgumentException(DomainErrorMessages.UpdatedByRequired, nameof(updatedBy));
        }

        return new Draft
        {
            ExhibitionId = exhibitionId,
            BasedOnVersionId = basedOnVersionId,
            Content = content,
            UpdatedBy = updatedBy,
            UpdatedAt = updatedAtUtc
        };
    }

    // non static, because method replaces specific instance of an object
    public void Replace(ExhibitionContent content, string updatedBy, DateTime updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (string.IsNullOrWhiteSpace(updatedBy))
        {
            throw new ArgumentException(DomainErrorMessages.UpdatedByRequired, nameof(updatedBy));
        }

        Content = content;
        UpdatedBy = updatedBy;
        UpdatedAt = updatedAtUtc;
    }
}
