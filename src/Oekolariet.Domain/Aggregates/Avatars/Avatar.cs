namespace Oekolariet.Domain.Aggregates.Avatars;

public sealed class Avatar
{
    // Saved games refer to this stable key when showing earlier results.
    public string Key { get; private set; } = string.Empty;

    // Existing avatars have a description that the guest UI can use as alt text.
    public string Name { get; private set; } = string.Empty;

    public string ImageUrl { get; private set; } = string.Empty;

    // Active avatars appear in the guest's avatar selection.
    public bool IsActive { get; private set; }

    // Deleted avatars are hidden from the CMS catalog.
    // Their key and image are kept for games that already used them.
    public bool IsDeleted { get; private set; }

    private Avatar() { } // Used by EF Core.

    public static Avatar Create(string key, string name, string imageUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(imageUrl);

        return new Avatar
        {
            Key = key.Trim(),
            Name = name.Trim(),
            ImageUrl = imageUrl.Trim(),
            IsActive = true
        };
    }

    // A CMS upload starts unchecked. The editor chooses when to use it.
    public static Avatar CreateForCatalog(string key, string imageUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(imageUrl);

        return new Avatar
        {
            Key = key.Trim(),
            ImageUrl = imageUrl.Trim(),
            IsActive = false
        };
    }

    public void SetSelected(bool selected)
    {
        if (selected && IsDeleted)
        {
            throw new InvalidOperationException(
                "En slettet avatar kan ikke vælges til quizzen.");
        }

        IsActive = selected;
    }

    public void RemoveFromCatalog()
    {
        IsActive = false;
        IsDeleted = true;
    }
}
