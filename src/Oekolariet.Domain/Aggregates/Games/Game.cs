using Oekolariet.Domain.Content;
using Oekolariet.Domain.Exceptions;

namespace Oekolariet.Domain.Aggregates.Games;

public sealed class Game
{
    private const int PointsPerCorrectAnswer = 10;
    private const int WrongAnswerPenaltySeconds = 2;

    private readonly List<GameAnswer> _answers = [];

    public Guid Id { get; private set; }
    public Guid VersionId { get; private set; }
    public int GuestNumber { get; private set; }
    public string AvatarKey { get; private set; } = string.Empty;
    public DateTime StartedAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public int Score { get; private set; }
    public IReadOnlyCollection<GameAnswer> Answers => _answers.AsReadOnly();

    private Game() { } // Used by EF Core when loading a saved game.

    public static Game Start(
        Guid id,
        Guid versionId,
        int guestNumber,
        string avatarKey,
        DateTime startedAtUtc,
        TimeSpan duration)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(DomainErrorMessages.IdRequired, nameof(id));
        }

        if (versionId == Guid.Empty)
        {
            throw new ArgumentException(
                DomainErrorMessages.PublishedVersionRequired, nameof(versionId));
        }

        if (guestNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(guestNumber), DomainErrorMessages.GuestNumberMustBePositive);
        }

        if (string.IsNullOrWhiteSpace(avatarKey))
        {
            throw new DomainException(DomainErrorMessages.AvatarRequired);
        }

        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(duration), DomainErrorMessages.GameDurationMustBePositive);
        }

        return new Game
        {
            Id = id,
            VersionId = versionId,
            GuestNumber = guestNumber,
            AvatarKey = avatarKey.Trim(),
            StartedAt = startedAtUtc,
            EndsAt = startedAtUtc.Add(duration),
            Score = 0
        };
    }

    // An answer submitted exactly at the deadline is already too late.
    public bool HasExpired(DateTime nowUtc) => nowUtc >= EndsAt;

    public void Complete(DateTime completedAtUtc)
    {
        // Keep the finish time from the first completion.
        CompletedAtUtc ??= completedAtUtc;
    }

    // Returns true if the answer was correct, false if it was incorrect.
    public bool SubmitAnswer(SortingItem item, Guid selectedCategoryId, DateTime answeredAtUtc)
    {
        if (HasExpired(answeredAtUtc))
        {
            throw new DomainConflictException(DomainErrorMessages.GameExpired);
        }

        if (selectedCategoryId == Guid.Empty)
        {
            throw new DomainException(DomainErrorMessages.CategoryRequired);
        }

        if (_answers.Any(answer => answer.ItemId == item.Id))
        {
            throw new DomainConflictException(DomainErrorMessages.ItemAlreadyAnswered);
        }

        bool isCorrect = item.IsCorrectlySortedInto(selectedCategoryId);

        // A wrong answer also uses up the item for this round.
        _answers.Add(new GameAnswer(Id, item.Id));

        if (isCorrect)
        {
            Score += PointsPerCorrectAnswer;
        }
        else
        {
            // If the penalty uses up the remaining time, the round expires immediately.
            var reducedDeadline = EndsAt.AddSeconds(-WrongAnswerPenaltySeconds);
            EndsAt = reducedDeadline > answeredAtUtc ? reducedDeadline : answeredAtUtc;
        }

        return isCorrect;
    }
}
