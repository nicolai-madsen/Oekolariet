using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Infrastructure;
using Oekolariet.Infrastructure.Seeding;
using Oekolariet.Shared.Games;

namespace Oekolariet.Api.Tests;

[Collection("ApiTests")]
public sealed class HistoricalAvatarApiTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task GetHighscores_AfterAvatarIsDeleted_KeepsOriginalImageUrl()
    {
        var clock = new TestClock(
            new DateTimeOffset(2026, 7, 5, 10, 0, 0, TimeSpan.Zero));

        await using var factory = fixture.CreateFactoryWithClock(clock);
        using var client = factory.CreateClient();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OekolarietDbContext>();

        // Use a separate avatar so the five seeded choices stay available to other tests.
        var avatarKey = $"test-{Guid.NewGuid():N}";
        var imageUrl = $"/api/v1/media/{Guid.NewGuid()}";
        var avatar = Avatar.CreateForCatalog(avatarKey, imageUrl);
        avatar.SetSelected(true);

        db.Set<Avatar>().Add(avatar);
        await db.SaveChangesAsync();

        SortingGameDto game;

        try
        {
            using var startResponse = await client.PostAsJsonAsync(
                "/api/v1/games",
                new StartGameRequest(SeedIds.Exhibition, avatarKey));

            Assert.Equal(HttpStatusCode.Created, startResponse.StatusCode);

            var result = await startResponse.Content.ReadFromJsonAsync<GameDto>();
            game = Assert.IsType<SortingGameDto>(result);

            // Finish the round before removing the avatar from the catalog.
            clock.UtcNow = new DateTimeOffset(game.EndsAtUtc, TimeSpan.Zero);

            using var completeResponse = await client.PostAsync(
                $"/api/v1/games/{game.GameId}/complete-expired", content: null);

            Assert.Equal(HttpStatusCode.NoContent, completeResponse.StatusCode);
        }
        finally
        {
            // The test database is shared, so always remove the extra active choice.
            avatar.RemoveFromCatalog();
            await db.SaveChangesAsync();
        }

        var choices = await client.GetFromJsonAsync<List<AvatarDto>>(
            "/api/v1/avatars");

        Assert.NotNull(choices);
        Assert.DoesNotContain(choices, choice => choice.Key == avatarKey);

        var scores = await client.GetFromJsonAsync<List<HighscoreEntryDto>>(
            $"/api/v1/games/{game.GameId}/highscores");

        Assert.NotNull(scores);
        var entry = Assert.Single(scores, score => score.GuestNumber == game.GuestNumber);
        Assert.Equal(avatarKey, entry.AvatarKey);
        Assert.Equal(imageUrl, entry.AvatarImageUrl);
    }
}
