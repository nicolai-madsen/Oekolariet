using System.Net;
using System.Net.Http.Headers;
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

    // Helper method: PUT a draft with an If-Match header for concurrency control
    private async Task<HttpResponseMessage> PutDraftAsync(string path, DraftDto draft, EntityTagHeaderValue etag)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, path)
        {
            Content = JsonContent.Create(draft)
        };
        request.Headers.IfMatch.Add(etag);
        return await fixture.EditorClient.SendAsync(request);
    }

    // Helper method: POST a draft with an If-Match header for concurrency control
    private async Task<HttpResponseMessage> PublishDraftAsync(string draftPath, EntityTagHeaderValue etag)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{draftPath}/publish");
        request.Headers.IfMatch.Add(etag);
        return await fixture.EditorClient.SendAsync(request);
    }

    [Fact]
    public async Task ReplaceDraft_SavesContent_AndIgnoresUpdatedByFromClient()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        // Create a draft first (POST)
        using var createResponse = await fixture.EditorClient.PostAsync(path, content: null);
        var draft = await createResponse.Content.ReadFromJsonAsync<DraftDto>();
        var etag = createResponse.Headers.ETag;
        Assert.NotNull(etag); // also proves that Create sends the ETag header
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

        using var putResponse = await PutDraftAsync(path, request, etag);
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
    public async Task ReplaceDraft_WithUnknownLayout_ReturnsBadRequest()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        using var createResponse = await fixture.EditorClient.PostAsync(path, content: null);
        var draft = await createResponse.Content.ReadFromJsonAsync<DraftDto>();
        var etag = createResponse.Headers.ETag;
        Assert.NotNull(etag);
        Assert.NotNull(draft);

        var request = draft with
        {
            Pages = [new PageDto(Guid.NewGuid(), 1, "6", "#ffffff", "icejjfish", null)]
        };

        using var response = await PutDraftAsync(path, request, etag);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ReplaceDraft_WithStaleETag_ReturnsPreconditionFailed()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        using var createResponse = await fixture.EditorClient.PostAsync(path, content: null);
        var draft = await createResponse.Content.ReadFromJsonAsync<DraftDto>();
        var etag = createResponse.Headers.ETag;
        Assert.NotNull(etag);
        Assert.NotNull(draft);

        // Change the draft so the RowVersion changes and the ETag becomes stale
        var editorA = draft with { Pages = [new PageDto(Guid.NewGuid(), 1, "TextOnly", "A", "Editor A", null)] };
        using var putResponse1 = await PutDraftAsync(path, editorA, etag);
        Assert.Equal(HttpStatusCode.OK, putResponse1.StatusCode);

        // Try to PUT again with the stale ETag
        var editorB = draft with { Pages = [new PageDto(Guid.NewGuid(), 1, "TextOnly", "B", "Editor B", null)] };
        using var putResponse2 = await PutDraftAsync(path, editorB, etag);
        Assert.Equal(HttpStatusCode.PreconditionFailed, putResponse2.StatusCode);

        var saved = await fixture.EditorClient.GetFromJsonAsync<DraftDto>(path);
        Assert.NotNull(saved);
        Assert.Equal("Editor A", Assert.Single(saved.Pages).Body);
    }

    // Helper method: Create a draft with a playable game (1 category + 1 item pointing to it) and return the draft path
    private async Task<(string path, EntityTagHeaderValue etag)> CreatePlayableDraftAsync(Guid exhibitionId)
    {
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";

        using var createResponse = await fixture.EditorClient.PostAsync(path, content: null);
        var draft = await createResponse.Content.ReadFromJsonAsync<DraftDto>();
        var etag = createResponse.Headers.ETag;
        Assert.NotNull(etag); // also proves that Create sends the ETag header

        Assert.NotNull(draft);

        var category = new CategoryDto(Guid.NewGuid(), "Pap", MediaId: null);
        var item = new EditorItemDto(Guid.NewGuid(), "Mælkekarton", MediaId: null, category.Id, Explanation: null);

        using var putResponse = await PutDraftAsync(
            path, draft with { Game = new SortingEditorGameDto("Sortér", "", 60, [category], [item]) }, etag);

        var newEtag = putResponse.Headers.ETag;
        Assert.NotNull(newEtag);
        Assert.NotEqual(etag, newEtag); // the RowVersion changed, so the ETag must change too
        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);

        return (path, newEtag);
    }

    [Fact]
    public async Task PublishDraft_WithValidDraft_ReturnsCreated_AndRemovesDraft()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var (draftPath, etag) = await CreatePlayableDraftAsync(exhibitionId);

        using var response = await PublishDraftAsync(draftPath, etag);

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
        var draftPath = $"/api/v1/exhibitions/{exhibitionId}/draft";

        // No draft = no real ETag. A well-formed fake one gets us past the 428 check,
        // so we actually test the handler's 404
        var fakeEtag = new EntityTagHeaderValue("\"AAAAAAAAAAA=\"");

        using var response = await PublishDraftAsync(draftPath, fakeEtag);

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

        var etag = createResponse.Headers.ETag;
        Assert.NotNull(etag);

        using var response = await PublishDraftAsync(draftPath, etag);

        Assert.Equal((HttpStatusCode)422, response.StatusCode);

        // nothing was saved. The draft is still here
        using var draftResponse = await fixture.EditorClient.GetAsync(draftPath);
        Assert.Equal(HttpStatusCode.OK, draftResponse.StatusCode);
    }
    [Fact]
    public async Task PublishDraft_WithOnlyDeselectedItem_ReturnsUnprocessable_AndKeepsSelection() // ADR-0003: A draft must have at least one item selected for the quiz to be publishable
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var (path, etag) = await CreatePlayableDraftAsync(exhibitionId);

        var draft = await fixture.EditorClient.GetFromJsonAsync<DraftDto>(path);
        Assert.NotNull(draft);

        var game = Assert.IsType<SortingEditorGameDto>(draft.Game);
        var item = Assert.Single(game.Items);
        var deselectedItem = item with { IsSelectedForQuiz = false };

        using var save = await PutDraftAsync(
            path, draft with { Game = game with { Items = [deselectedItem] } }, etag);

        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        var savedEtag = save.Headers.ETag;
        Assert.NotNull(savedEtag);

        using var publish = await PublishDraftAsync(path, savedEtag);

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
        var (path, etag) = await CreatePlayableDraftAsync(exhibitionId);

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

        using var save = await PutDraftAsync(
            path, draft with { Game = game with { Items = [selected, deselected] } }, etag);
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        var savedEtag = save.Headers.ETag;
        Assert.NotNull(savedEtag);

        using var publish = await PublishDraftAsync(path, savedEtag);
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
        var (draftPath, etag) = await CreatePlayableDraftAsync(exhibitionId);

        using var publishResponse = await PublishDraftAsync(draftPath, etag);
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

    [Fact]
    public async Task PublishDraft_WithOrphanTile_ReturnsUnprocessable_AndKeepsDraft()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var (path, etag) = await CreatePlayableDraftAsync(exhibitionId);

        var draft = await fixture.EditorClient.GetFromJsonAsync<DraftDto>(path);
        Assert.NotNull(draft);

        var orphan = new TileDto("orphan", "does-not-exist", 1, "Forældreløs", null, null);

        using var save = await PutDraftAsync(path, draft with { Tiles = [.. draft.Tiles, orphan] }, etag);
        Assert.Equal(HttpStatusCode.OK, save.StatusCode); // saving an unfinished draft is allowed

        var savedEtag = save.Headers.ETag;
        Assert.NotNull(savedEtag);

        using var publish = await PublishDraftAsync(path, savedEtag);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, publish.StatusCode);

        using var draftResponse = await fixture.EditorClient.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, draftResponse.StatusCode);
    }
}

