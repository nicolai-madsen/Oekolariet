namespace Oekolariet.Shared.Games;

public sealed record HighscoreEntryDto(
    string AvatarKey,
    int GuestNumber,
    int Score)
{
    // Older games may refer to a key that has no matching avatar.
    public string? AvatarImageUrl { get; init; }
}
