namespace Oekolariet.Shared.Games;

public sealed record AnswerResultDto(
    bool IsCorrect,
    Guid CorrectCategoryId,
    string? Explanation,
    int AnsweredCount,
    int TotalCount,
    bool IsGameCompleted,
    DateTime EndsAtUtc); // This record represents the result of a user's answer in a game, including whether it was correct, the correct category ID, an optional explanation, the number of answered questions, the total number of questions, whether the game is completed, and the end time of the game in UTC.
