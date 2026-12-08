using Oekolariet.Shared.Drafts;

namespace Oekolariet.Application.Drafts;

// Looks like a DTO, but it also contains the RowVersion for ETag handling.
// Reason this aint a dto is that the RowVersion is not part of the draft, but part of the database row for the draft.
public sealed record DraftWithVersionDto(
    DraftDto Draft,
    byte[] RowVersion);
