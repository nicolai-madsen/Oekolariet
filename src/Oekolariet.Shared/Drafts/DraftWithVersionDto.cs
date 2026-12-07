namespace Oekolariet.Shared.Drafts;

public sealed record DraftWithVersionDto(
    DraftDto Draft,
    byte[] RowVersion);
