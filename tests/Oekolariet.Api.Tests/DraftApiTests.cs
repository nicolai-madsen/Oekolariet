using System.Net;
using System.Net.Http.Json;
using Oekolariet.Shared.Drafts;
using Oekolariet.Shared.Exhibitions;
using Oekolariet.Shared.Games;

namespace Oekolariet.Api.Tests;

// Run with Docker running. These tests call the draft endpoint through HTTP.
// Each test that creates a draft uses its own exhibition in the shared SQL Server database.
[Collection("ApiTests")]
public sealed class DraftApiTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task CreateDraft_ForUnpublishedExhibition_ReturnsCreatedWithLocation()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        using var response = await fixture.EditorClient.PostAsync(path, content: null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(path, response.Headers.Location?.OriginalString);

        var draft = await response.Content.ReadFromJsonAsync<DraftDto>();
        Assert.NotNull(draft);
        Assert.Equal(exhibitionId, draft.ExhibitionId);
        Assert.Equal("admin@oekolariet.test", draft.UpdatedBy); // the email comes from the token
    }

    [Fact]
    public async Task CreateDraft_ForUnknownExhibition_ReturnsNotFound()
    {
        var path = $"/api/v1/exhibitions/{Guid.NewGuid()}/draft";

        using var response = await fixture.EditorClient.PostAsync(path, content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateDraft_WhenDraftAlreadyExists_ReturnsConflict()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        // Create the first draft here so the conflict test can run on its own.
        using var firstResponse = await fixture.EditorClient.PostAsync(path, content: null);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        using var secondResponse = await fixture.EditorClient.PostAsync(path, content: null);

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task CreateDraft_WithoutLogin_ReturnsUnauthorized()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        // Client has no token, so default deny must stop it (AC-02)
        using var response = await fixture.Client.PostAsync(path, content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ReplaceDraft_SavesContent_AndIgnoresUpdatedByFromClient()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        // Create a draft first (POST)
        using var createResponse = await fixture.EditorClient.PostAsync(path, content: null);
        var draft = await createResponse.Content.ReadFromJsonAsync<DraftDto>();
        Assert.NotNull(draft);

        var category = new CategoryDto(Guid.NewGuid(), "Pap", MediaId: null);
        var item = new EditorItemDto(
            Id: Guid.NewGuid(),
            Name: "Æggebakke",
            MediaId: null,
            CorrectCategoryId: category.Id,
            Explanation: null);

        // "with" copies the record and replaces the listed properties (PUT)
        var request = draft with
        {
            UpdatedBy = "hacker@evildude.com", // this should be ignored by the server
            Pages = [new PageDto(Guid.NewGuid(), 1, "TextOnly", "Welcome, son", "Ændret via PUT", null)],
            Game = new SortingEditorGameDto("GameTitle", "GameIntro", 60, [category], [item])
        };

        using var putResponse = await fixture.EditorClient.PutAsJsonAsync(path, request);
        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);

        // Read it back with NEW request, so we can prove it was  saved (GET)
        var saved = await fixture.EditorClient.GetFromJsonAsync<DraftDto>(path);
        Assert.NotNull(saved);
        Assert.Equal("Ændret via PUT", Assert.Single(saved.Pages).Body);
        Assert.Equal("admin@oekolariet.test", saved.UpdatedBy);

        // GET #2 but with game
        var game = Assert.IsType<SortingEditorGameDto>(saved.Game);
        Assert.Equal("GameTitle", game.Title);
        Assert.Equal("GameIntro", game.Intro);
        Assert.Equal(60, game.DurationSeconds);
        var savedCategory = Assert.Single(game.Categories);
        Assert.Equal(category.Id, savedCategory.Id);
        Assert.Equal("Pap", savedCategory.Name);

        var savedItem = Assert.Single(game.Items);
        Assert.Equal(item.Id, savedItem.Id);
        Assert.Equal("Æggebakke", savedItem.Name);
        Assert.Equal(savedCategory.Id, savedItem.CorrectCategoryId);
    }

    [Fact]
    public async Task ReplaceDraft_WithUnkownLayout_ReturnsBadRequest()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        using var createResponse = await fixture.EditorClient.PostAsync(path, content: null);
        var draft = await createResponse.Content.ReadFromJsonAsync<DraftDto>();
        Assert.NotNull(draft);

        var request = draft with
        {
            Pages = [new PageDto(Guid.NewGuid(), 1, "6", "#ffffff", "icejjfish", null)]
        };

        using var response = await fixture.EditorClient.PutAsJsonAsync(path, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Helper method: Create a draft with a playable game (1 category + 1 item pointing to it) and return the draft path
    private async Task<string> CreatePlayableDraftAsync(Guid exhibitionId)
    {
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        using var createResponse = await fixture.EditorClient.PostAsync(path, content: null);
        var draft = await createResponse.Content.ReadFromJsonAsync<DraftDto>();
        Assert.NotNull(draft);

        var category = new CategoryDto(Guid.NewGuid(), "Pap", MediaId: null);
        var item = new EditorItemDto(Guid.NewGuid(), "Mælkekarton", MediaId: null, category.Id, Explanation: null);

        using var putResponse = await fixture.EditorClient.PutAsJsonAsync(
            path, draft with { Game = new SortingEditorGameDto("Sortér", "", 60, [category], [item]) });
        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);

        return path;
    }

    [Fact]
    public async Task PublishDraft_WithValidDraft_ReturnsCreated_AndRemovesDraft()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var draftPath = await CreatePlayableDraftAsync(exhibitionId);

        using var response = await fixture.EditorClient.PostAsync($"{draftPath}/publish", content: null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var version = await response.Content.ReadFromJsonAsync<VersionSummaryDto>();

        Assert.NotNull(version);
        Assert.Equal(1, version.VersionNumber); // First publish of a new exhibition
        Assert.Equal("admin@oekolariet.test", version.PublishedBy); // From token

        // The draft is gone and the new version is the active one
        using var draftResponse = await fixture.EditorClient.GetAsync(draftPath);
        Assert.Equal(HttpStatusCode.NotFound, draftResponse.StatusCode);

        var active = await fixture.Client.GetFromJsonAsync<ActiveVersionDto>($"/api/v1/exhibitions/{exhibitionId}/active-version");
        Assert.Equal(version.VersionId, active!.VersionId);
    }

    [Fact]
    public async Task PublishDraft_WithoutDraft_ReturnsNotFound()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();

        using var response = await fixture.EditorClient.PostAsync($"/api/v1/exhibitions/{exhibitionId}/draft/publish", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PublishDraft_WithGameWithoutItems_ReturnsUnprocessable_AndKeepsDraft()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var draftPath = $"/api/v1/exhibitions/{exhibitionId}/draft";

        // A new exhibition's draft starts with an empty game, so it can't be published
        using var createResponse = await fixture.EditorClient.PostAsync(draftPath, content: null);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var response = await fixture.EditorClient.PostAsync($"{draftPath}/publish", content: null);

        Assert.Equal((HttpStatusCode)422, response.StatusCode);

        // nothing was saved. The draft is still here
        using var draftResponse = await fixture.EditorClient.GetAsync(draftPath);
        Assert.Equal(HttpStatusCode.OK, draftResponse.StatusCode);
    }
    [Fact]
    public async Task PublishDraft_WithOnlyDeselectedItem_ReturnsUnprocessable_AndKeepsSelection() // ADR-0003: A draft must have at least one item selected for the quiz to be publishable
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = await CreatePlayableDraftAsync(exhibitionId);

        var draft = await fixture.EditorClient.GetFromJsonAsync<DraftDto>(path);
        Assert.NotNull(draft);

        var game = Assert.IsType<SortingEditorGameDto>(draft.Game);
        var item = Assert.Single(game.Items);
        var deselectedItem = item with { IsSelectedForQuiz = false };

        using var save = await fixture.EditorClient.PutAsJsonAsync(
            path, draft with { Game = game with { Items = [deselectedItem] } });

        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        using var publish = await fixture.EditorClient.PostAsync(
            $"{path}/publish", content: null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, publish.StatusCode);

        // A rejected publish must keep the draft, its item and its saved selection.
        var savedDraft = await fixture.EditorClient.GetFromJsonAsync<DraftDto>(path);
        Assert.NotNull(savedDraft);

        var savedGame = Assert.IsType<SortingEditorGameDto>(savedDraft.Game);
        var savedItem = Assert.Single(savedGame.Items);

        Assert.Equal(item.Id, savedItem.Id);
        Assert.False(savedItem.IsSelectedForQuiz);
    }

    [Fact]
    public async Task PublishedQuiz_WithOneSelectedItem_OnlyAcceptsThatItem_AndCompletesAfterOneAnswer() // ADR-0003: A published quiz must have at least one item selected for the quiz to be playable
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = await CreatePlayableDraftAsync(exhibitionId);

        var draft = await fixture.EditorClient.GetFromJsonAsync<DraftDto>(path);
        Assert.NotNull(draft);

        var game = Assert.IsType<SortingEditorGameDto>(draft.Game);
        var selected = Assert.Single(game.Items);
        var deselected = selected with
        {
            Id = Guid.NewGuid(),
            Name = "Fravalgt genstand",
            IsSelectedForQuiz = false
        };

        using var save = await fixture.EditorClient.PutAsJsonAsync(
            path, draft with { Game = game with { Items = [selected, deselected] } });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        using var publish = await fixture.EditorClient.PostAsync(
            $"{path}/publish", content: null);
        Assert.Equal(HttpStatusCode.Created, publish.StatusCode);

        using var start = await fixture.Client.PostAsJsonAsync(
            "/api/v1/games", new StartGameRequest(exhibitionId, "odder"));
        Assert.Equal(HttpStatusCode.Created, start.StatusCode);

        var startedGame = Assert.IsType<SortingGameDto>(
            await start.Content.ReadFromJsonAsync<GameDto>());

        Assert.Equal(selected.Id, Assert.Single(startedGame.Items).Id);

        var answerPath = $"/api/v1/games/{startedGame.GameId}/answers";

        // A catalog item excluded from this quiz cannot be answered by ID.
        using var rejected = await fixture.Client.PostAsJsonAsync(
            answerPath, new AnswerRequest(deselected.Id, deselected.CorrectCategoryId));
        Assert.Equal(HttpStatusCode.NotFound, rejected.StatusCode);

        using var accepted = await fixture.Client.PostAsJsonAsync(
            answerPath, new AnswerRequest(selected.Id, selected.CorrectCategoryId));
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);

        var result = await accepted.Content.ReadFromJsonAsync<AnswerResultDto>();
        Assert.NotNull(result);
        Assert.True(result.IsCorrect);
        Assert.Equal(1, result.AnsweredCount);
        Assert.Equal(1, result.TotalCount);
        Assert.True(result.IsGameCompleted);
    }

    [Fact]
    public async Task DiscardDraft_WithDraft_ReturnsNoContent_AndRemovesDraft()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        using var createResponse = await fixture.EditorClient.PostAsync(path, content: null);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var response = await fixture.EditorClient.DeleteAsync(path);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var draftResponse = await fixture.EditorClient.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, draftResponse.StatusCode);
    }

    [Fact]
    public async Task DiscardDraft_WithoutDraft_ReturnsNotFound()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();

        using var response = await fixture.EditorClient.DeleteAsync($"/api/v1/exhibitions/{exhibitionId}/draft");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DiscardDraft_WithoutLogin_ReturnsUnauthorized()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();

        using var response = await fixture.Client.DeleteAsync($"/api/v1/exhibitions/{exhibitionId}/draft");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DiscardDraft_ThenCreateDraft_ReturnsCreated()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        using var firstCreate = await fixture.EditorClient.PostAsync(path, content: null);
        Assert.Equal(HttpStatusCode.Created, firstCreate.StatusCode);

        using var discard = await fixture.EditorClient.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, discard.StatusCode);

        using var secondCreate = await fixture.EditorClient.PostAsync(path, content: null);

        Assert.Equal(HttpStatusCode.Created, secondCreate.StatusCode);
    }

    [Fact]
    public async Task DiscardDraft_KeepsActiveVersion()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var draftPath = await CreatePlayableDraftAsync(exhibitionId);

        using var publishResponse = await fixture.EditorClient.PostAsync($"{draftPath}/publish", content: null);
        var published = await publishResponse.Content.ReadFromJsonAsync<VersionSummaryDto>();
        Assert.NotNull(published);

        using var createResponse = await fixture.EditorClient.PostAsync(draftPath, content: null);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var discardResponse = await fixture.EditorClient.DeleteAsync(draftPath);
        Assert.Equal(HttpStatusCode.NoContent, discardResponse.StatusCode);

        var active = await fixture.Client.GetFromJsonAsync<ActiveVersionDto>($"/api/v1/exhibitions/{exhibitionId}/active-version");
        Assert.Equal(published.VersionId, active!.VersionId);
    }

    [Fact]
    public async Task DiscardDraft_TwiceAtTheSameTime_ReturnsOneNoContentAndOneNotFound()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        using var createResponse = await fixture.EditorClient.PostAsync(path, content: null);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var responses = await Task.WhenAll(
            fixture.EditorClient.DeleteAsync(path),
            fixture.EditorClient.DeleteAsync(path));

        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.NotFound);
    }
}

