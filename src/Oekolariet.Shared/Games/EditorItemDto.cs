namespace Oekolariet.Shared.Games;

public sealed record EditorItemDto(
    Guid Id,
    string Name,
    Guid? MediaId,
    Guid CorrectCategoryId,
    string? Explanation)
{
    // Older clients may omit this field when saving a draft.
    public bool IsSelectedForQuiz { get; init; } = true;
}
