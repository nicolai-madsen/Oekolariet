using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Application.Exhibitions;
using Oekolariet.Shared.Games;

namespace Oekolariet.Application.Games;

public sealed class SubmitAnswerHandler(
    IGameRepository games,
    IExhibitionVersionRepository versions,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<AnswerResultDto> HandleAsync(
        Guid gameId,
        Guid itemId,
        Guid categoryId,
        CancellationToken ct)
    {
        var game = await games.GetByIdAsync(gameId, ct)
            ?? throw new NotFoundException("Spil", gameId);

        // Use the version the guest started with, even if a newer one has been published.
        var version = await versions.GetByIdAsync(game.VersionId, ct)
            ?? throw new InvalidOperationException(
                ApplicationErrorMessages.GameVersionMissing(game.VersionId));

        var content = version.Content.Game;

        // Only items selected in this version can be answered and count towards completion.
        var selectedItems = content.Items
            .Where(item => item.IsSelectedForQuiz)
            .ToList();

        var item = selectedItems.FirstOrDefault(item => item.Id == itemId)
            ?? throw new NotFoundException("Genstand", itemId);

        content.EnsureCategoryExists(categoryId);

        var answeredAtUtc = clock.GetUtcNow().UtcDateTime;
        var isCorrect = game.SubmitAnswer(item, categoryId, answeredAtUtc); // Submit the answer and apply any time penalty for a wrong answer.

        // Check the deadline after SubmitAnswer has applied any time penalty.
        var answeredCount = game.Answers.Count;
        var totalCount = selectedItems.Count;
        var isGameCompleted = answeredCount == totalCount || game.HasExpired(answeredAtUtc);

        if (isGameCompleted)
        {
            game.Complete(answeredAtUtc);
        }

        // Save the answer, updated deadline and any completion time together.
        await unitOfWork.SaveChangesAsync(ct);

        return new AnswerResultDto(
            IsCorrect: isCorrect,
            CorrectCategoryId: item.CorrectCategoryId,
            Explanation: item.Explanation,
            AnsweredCount: answeredCount,
            TotalCount: totalCount,
            IsGameCompleted: isGameCompleted,
            EndsAtUtc: game.EndsAt);
    }
}
