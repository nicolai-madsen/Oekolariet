namespace Oekolariet.Shared.Exhibitions;

public sealed record VersionSummaryDto(
    Guid VersionId,
    int VersionNumber,
    DateTime PublishedAt,
    string PublishedBy,
    bool IsActive);
