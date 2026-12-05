using System.Net;
using System.Net.Http.Json;
using Oekolariet.Domain.Content;
using Oekolariet.Infrastructure.Seeding;
using Oekolariet.Shared.Games;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oekolariet.Infrastructure;

namespace Oekolariet.Api.Tests;

// Uses the shared SQL Server container to verify that an item can only be answered once per game.
[Collection("ApiTests")]
public sealed class SubmitAnswerApiTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task SubmitAnswer_WhenSameItemIsSubmittedTwice_ReturnsOkThenConflict()
    {
        var clock = new TestClock(
            new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero));

        await using var factory = fixture.CreateFactoryWithClock(clock);
        using var client = factory.CreateClient();

        var (game, firstItem, wrongCategory) = await StartTwoItemGameAsync(client);
        var answer = new AnswerRequest(firstItem.Id, wrongCategory.Id);
        var path = $"/api/v1/games/{game.GameId}/answers";
        var expectedDeadline = game.EndsAtUtc.AddSeconds(-2);

        using var firstResponse = await client.PostAsJsonAsync(path, answer);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var result = await firstResponse.Content.ReadFromJsonAsync<AnswerResultDto>();
        Assert.NotNull(result);
        Assert.False(result.IsCorrect);
        Assert.False(result.IsGameCompleted);
        Assert.Equal(firstItem.CorrectCategoryId, result.CorrectCategoryId);
        Assert.Equal(1, result.AnsweredCount);
        Assert.Equal(expectedDeadline, result.EndsAtUtc);

        using var retry = await client.PostAsJsonAsync(path, answer);

        Assert.Equal(HttpStatusCode.Conflict, retry.StatusCode);

        // Read through a fresh DbContext to verify that the retry did not save a second penalty.
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OekolarietDbContext>();
        var savedGame = await db.Games.AsNoTracking().SingleAsync(g => g.Id == game.GameId);

        Assert.Equal(expectedDeadline, savedGame.EndsAt);
        Assert.Null(savedGame.CompletedAtUtc);
    }

    [Fact]
    public async Task SubmitAnswer_WhenNewVersionIsPublished_UsesVersionFromGameStart()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var plastic = new Category(Guid.NewGuid(), "Plast", null);
        var cardboard = new Category(Guid.NewGuid(), "Pap", null);
        var item = new SortingItem(Guid.NewGuid(), "Testgenstand", null, plastic.Id, null);

        var quiz = new SortingGame("Testquiz", "Vælg en spand", 300, [plastic, cardboard], [item]);
        var content = ExhibitionContent.Empty with { Game = quiz };
        var firstVersionId = await fixture.PublishVersionAsync(exhibitionId, content);

        using var startResponse = await fixture.Client.PostAsJsonAsync(
            "/api/v1/games", new StartGameRequest(exhibitionId, "odder"));

        Assert.Equal(HttpStatusCode.Created, startResponse.StatusCode);
        var game = Assert.IsType<SortingGameDto>(
            await startResponse.Content.ReadFromJsonAsync<GameDto>());
        Assert.Equal(firstVersionId, game.VersionId);

        // Keep the item and category IDs so only the correct answer changes between versions.
        var updatedItem = item with { CorrectCategoryId = cardboard.Id };
        var updatedContent = content with { Game = quiz with { Items = [updatedItem] } };
        var secondVersionId = await fixture.PublishVersionAsync(exhibitionId, updatedContent);
        Assert.NotEqual(firstVersionId, secondVersionId);

        using var answerResponse = await fixture.Client.PostAsJsonAsync(
            $"/api/v1/games/{game.GameId}/answers", new AnswerRequest(item.Id, plastic.Id));

        Assert.Equal(HttpStatusCode.OK, answerResponse.StatusCode);
        var result = await answerResponse.Content.ReadFromJsonAsync<AnswerResultDto>();
        Assert.NotNull(result);
        Assert.True(result.IsCorrect);
        Assert.Equal(plastic.Id, result.CorrectCategoryId);
    }

    [Fact]
    public async Task SubmitAnswer_OnlyFinalAnswerAddsRoundToHighscoresWithFinalScore() // Verifies that only the final answer that completes the game adds a highscore entry with the final score.
    {
        var (game, bottle, wrongCategory) = await StartTwoItemGameAsync(fixture.Client);
        var box = Assert.Single(game.Items, item => item.Id != bottle.Id);

        var answersUrl = $"/api/v1/games/{game.GameId}/answers";
        var highscoresUrl = $"/api/v1/games/{game.GameId}/highscores";

        // Cardboard is wrong for the bottle and correct for the box.
        using var firstResponse = await fixture.Client.PostAsJsonAsync(
            answersUrl, new AnswerRequest(bottle.Id, wrongCategory.Id));

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var firstAnswer = await firstResponse.Content.ReadFromJsonAsync<AnswerResultDto>();
        Assert.NotNull(firstAnswer);
        Assert.False(firstAnswer.IsCorrect);
        Assert.False(firstAnswer.IsGameCompleted);

        var beforeCompletion = await fixture.Client
            .GetFromJsonAsync<List<HighscoreEntryDto>>(highscoresUrl);

        Assert.NotNull(beforeCompletion);
        Assert.DoesNotContain(beforeCompletion, row => row.GuestNumber == game.GuestNumber);

        using var finalResponse = await fixture.Client.PostAsJsonAsync(
            answersUrl, new AnswerRequest(box.Id, wrongCategory.Id));

        Assert.Equal(HttpStatusCode.OK, finalResponse.StatusCode);
        var finalAnswer = await finalResponse.Content.ReadFromJsonAsync<AnswerResultDto>();
        Assert.NotNull(finalAnswer);
        Assert.True(finalAnswer.IsCorrect);
        Assert.True(finalAnswer.IsGameCompleted);

        var afterCompletion = await fixture.Client
            .GetFromJsonAsync<List<HighscoreEntryDto>>(highscoresUrl);

        Assert.NotNull(afterCompletion);
        var entry = Assert.Single(afterCompletion, row => row.GuestNumber == game.GuestNumber);
        Assert.Equal(10, entry.Score);
        Assert.Equal("pindsvin", entry.AvatarKey);
    }
    [Fact]
    public async Task SubmitAnswer_AtDeadline_ReturnsConflict()
    {
        var clock = new TestClock(
            new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero));

        await using var factory = fixture.CreateFactoryWithClock(clock);
        using var client = factory.CreateClient();

        using var startResponse = await client.PostAsJsonAsync(
            "/api/v1/games", new StartGameRequest(SeedIds.Exhibition, "odder"));

        Assert.Equal(HttpStatusCode.Created, startResponse.StatusCode);

        var game = Assert.IsType<SortingGameDto>(
            await startResponse.Content.ReadFromJsonAsync<GameDto>());

        var answer = new AnswerRequest(game.Items.First().Id, game.Categories.First().Id);
        clock.UtcNow = new DateTimeOffset(game.EndsAtUtc, TimeSpan.Zero);

        using var response = await client.PostAsJsonAsync(
            $"/api/v1/games/{game.GameId}/answers", answer);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task SubmitAnswer_WhenPenaltyExpiresRound_CompletesGameImmediately() // Verifies that the game ends immediately when the penalty expires, even if there are unanswered items.
    {
        var clock = new TestClock(
            new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero));

        await using var factory = fixture.CreateFactoryWithClock(clock);
        using var client = factory.CreateClient();

        var (game, firstItem, wrongCategory) = await StartTwoItemGameAsync(client);

        // One item will still be unanswered when the penalty ends the round.
        clock.UtcNow = new DateTimeOffset(game.EndsAtUtc.AddSeconds(-1));

        using var response = await client.PostAsJsonAsync(
            $"/api/v1/games/{game.GameId}/answers",
            new AnswerRequest(firstItem.Id, wrongCategory.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AnswerResultDto>();
        Assert.NotNull(result);
        Assert.False(result.IsCorrect);
        Assert.Equal(1, result.AnsweredCount);
        Assert.Equal(2, result.TotalCount);
        Assert.True(result.IsGameCompleted);
        Assert.Equal(clock.UtcNow.UtcDateTime, result.EndsAtUtc);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OekolarietDbContext>();
        var savedGame = await db.Games.AsNoTracking().SingleAsync(g => g.Id == game.GameId);

        Assert.Equal(clock.UtcNow.UtcDateTime, savedGame.EndsAt);
        Assert.Equal(clock.UtcNow.UtcDateTime, savedGame.CompletedAtUtc);
    }

    private async Task<(SortingGameDto Game, SortingItem FirstItem, Category WrongCategory)> //Helping method to start a game with two items and return the game DTO, the first item, and a wrong category for testing.
    StartTwoItemGameAsync(HttpClient client)
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();

        var plastic = new Category(Guid.NewGuid(), "Plast", null);
        var cardboard = new Category(Guid.NewGuid(), "Pap", null);

        var bottle = new SortingItem(Guid.NewGuid(), "Testflaske", null, plastic.Id, null);
        var box = new SortingItem(Guid.NewGuid(), "Testæske", null, cardboard.Id, null);

        var quiz = new SortingGame(
            "Testquiz", "Vælg en spand", 300,
            [plastic, cardboard], [bottle, box]);

        await fixture.PublishVersionAsync(
            exhibitionId, ExhibitionContent.Empty with { Game = quiz });

        using var response = await client.PostAsJsonAsync(
            "/api/v1/games", new StartGameRequest(exhibitionId, "pindsvin"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var game = Assert.IsType<SortingGameDto>(
            await response.Content.ReadFromJsonAsync<GameDto>());

        return (game, bottle, cardboard);
    }
}
