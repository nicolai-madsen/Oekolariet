namespace Oekolariet.Shared.Games;

// The CMS uses IsActive to show which avatars are selected for the quiz.
public sealed record AvatarCatalogEntryDto(
    string Key,
    string ImageUrl,
    bool IsActive);
