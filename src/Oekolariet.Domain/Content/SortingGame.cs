using Oekolariet.Domain.Exceptions;

namespace Oekolariet.Domain.Content;

public sealed record SortingGame(
    string Title,
    string Intro,
    int DurationSeconds,
    IReadOnlyList<Category> Categories,
    IReadOnlyList<SortingItem> Items)
{
    // A draft may start empty, but publishing requires at least one item.
    public static SortingGame Empty { get; } = new("", "", 30, [], []);

    public IReadOnlyList<string> ValidateForPublish()
    {
        var errors = new List<string>();

        if (!Items.Any(item => item.IsSelectedForQuiz))
        {
            errors.Add(DomainErrorMessages.GameHasNoItems);
        }

        var categoryIds = Categories.Select(category => category.Id).ToHashSet();

        foreach (var item in Items.Where(item => !categoryIds.Contains(item.CorrectCategoryId)))
        {
            errors.Add(DomainErrorMessages.ItemReferencesUnknownCategory(item.Name));
        }

        return errors;
    }

    public void EnsureCategoryExists(Guid categoryId)
    {
        if (!Categories.Any(category => category.Id == categoryId))
        {
            throw new DomainException(DomainErrorMessages.CategoryNotInGame);
        }
    }
}

public sealed record Category(Guid Id, string Name, Guid? MediaId);

public sealed record SortingItem(
    Guid Id,
    string Name,
    Guid? MediaId,
    Guid CorrectCategoryId,
    string? Explanation)
{
    // Older drafts and published versions have no selection flag.
    // Their items stay selected when the content is loaded.
    public bool IsSelectedForQuiz { get; init; } = true;

    public bool IsCorrectlySortedInto(Guid selectedCategoryId)
    {
        return selectedCategoryId == CorrectCategoryId;
    }
}
