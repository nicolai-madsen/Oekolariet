using System.Net;
using System.Net.Http.Json;
using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Api.Tests;

[Collection("ApiTests")]
public sealed class UpdateAvatarCatalogApiTests(ApiTestFixture fixture)
{
    private const string CatalogPath = "/api/v1/avatars/catalog";

    [Fact]
    public async Task UpdateCatalog_ReplacesAndDeletesAnActiveAvatarInOneSave()
    {
        var originalKeys = await GetActiveKeysAsync();
        Assert.Equal(5, originalKeys.Count);

        var temporary = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}", "/images/temporary.png");

        await fixture.AddAvatarsAsync(temporary);

        try
        {
            // Swap one active avatar for the temporary avatar.
            var changedKeys = originalKeys.Skip(1).Append(temporary.Key).ToList();
            using var firstSave = await SaveAsync(changedKeys, []);
            Assert.Equal(HttpStatusCode.NoContent, firstSave.StatusCode);

            var afterFirstSave = await GetActiveKeysAsync();
            Assert.Equal(changedKeys.Order(), afterFirstSave.Order());

            // Restore the original five and delete the active temporary avatar together.
            using var secondSave = await SaveAsync(originalKeys, [temporary.Key]);
            Assert.Equal(HttpStatusCode.NoContent, secondSave.StatusCode);

            Assert.Equal(originalKeys, await GetActiveKeysAsync());

            var catalog = await fixture.EditorClient
                .GetFromJsonAsync<List<AvatarCatalogEntryDto>>(CatalogPath);

            Assert.NotNull(catalog);
            Assert.DoesNotContain(catalog, avatar => avatar.Key == temporary.Key);
        }
        finally
        {
            using var restore = await SaveAsync(originalKeys, [temporary.Key]);
            restore.EnsureSuccessStatusCode();
        }
    }

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    public async Task UpdateCatalog_WithWrongSelectionCount_ReturnsBadRequest(int count)
    {
        var originalKeys = await GetActiveKeysAsync();
        var extra = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}", "/images/extra.png");

        await fixture.AddAvatarsAsync(extra);

        var selectedKeys = originalKeys.Append(extra.Key).Take(count).ToList();

        using var response = await SaveAsync(selectedKeys, []);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(originalKeys, await GetActiveKeysAsync());
    }

    [Fact]
    public async Task UpdateCatalog_WithDuplicateSelection_ReturnsBadRequest()
    {
        var originalKeys = await GetActiveKeysAsync();
        var selectedKeys = originalKeys.Take(4).Append(originalKeys[0]).ToList();

        using var response = await SaveAsync(selectedKeys, []);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(originalKeys, await GetActiveKeysAsync());
    }

    [Fact]
    public async Task UpdateCatalog_WhenSelectedAvatarIsAlsoDeleted_ReturnsBadRequest()
    {
        var originalKeys = await GetActiveKeysAsync();

        using var response = await SaveAsync(originalKeys, [originalKeys[0]]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(originalKeys, await GetActiveKeysAsync());
    }

    [Fact]
    public async Task UpdateCatalog_WhenSelectedAvatarWasDeleted_RejectsTheEntireSave()
    {
        var originalKeys = await GetActiveKeysAsync();

        var removed = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}", "/images/removed.png");
        removed.RemoveFromCatalog();

        var stillInCatalog = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}", "/images/keep.png");

        await fixture.AddAvatarsAsync(removed, stillInCatalog);

        var selectedKeys = originalKeys.Skip(1).Append(removed.Key).ToList();

        using var response = await SaveAsync(selectedKeys, [stillInCatalog.Key]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(originalKeys, await GetActiveKeysAsync());

        var catalog = await fixture.EditorClient
            .GetFromJsonAsync<List<AvatarCatalogEntryDto>>(CatalogPath);

        Assert.NotNull(catalog);
        Assert.Contains(catalog, avatar => avatar.Key == stillInCatalog.Key);
    }

    [Fact]
    public async Task UpdateCatalog_WithoutLogin_ReturnsUnauthorized()
    {
        var request = new UpdateAvatarCatalogRequest(await GetActiveKeysAsync(), []);

        using var response = await fixture.Client.PutAsJsonAsync(CatalogPath, request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private Task<HttpResponseMessage> SaveAsync(List<string> selected, List<string> deleted)
    {
        var request = new UpdateAvatarCatalogRequest(selected, deleted);
        return fixture.EditorClient.PutAsJsonAsync(CatalogPath, request);
    }

    private async Task<List<string>> GetActiveKeysAsync()
    {
        var avatars = await fixture.Client
            .GetFromJsonAsync<List<AvatarDto>>("/api/v1/avatars");

        Assert.NotNull(avatars);
        return avatars.Select(avatar => avatar.Key).ToList();
    }

    [Fact]
    public async Task UpdateCatalog_ConcurrentUpdates_PreservesFiveActiveAvatars()
    {
        var originalKeys = await GetActiveKeysAsync();

        Assert.Equal(5, originalKeys.Count);

        var firstAvatar = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}",
            "/images/first.png");

        var secondAvatar = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}",
            "/images/second.png");

        await fixture.AddAvatarsAsync(firstAvatar, secondAvatar);

        try
        {
            var firstSelection = originalKeys
                .Skip(1)
                .Append(firstAvatar.Key)
                .ToList();

            var secondSelection = originalKeys
                .Where(key => key != originalKeys[1])
                .Append(secondAvatar.Key)
                .ToList();

            // Submit two different catalog selections concurrently.
            var firstSave = SaveAsync(firstSelection, []);
            var secondSave = SaveAsync(secondSelection, []);

            await Task.WhenAll(firstSave, secondSave);

            using var firstResponse = await firstSave;
            using var secondResponse = await secondSave;

            Assert.Contains(
                firstResponse.StatusCode,
                new[]
                {
                HttpStatusCode.NoContent,
                HttpStatusCode.Conflict
                });

            Assert.Contains(
                secondResponse.StatusCode,
                new[]
                {
                HttpStatusCode.NoContent,
                HttpStatusCode.Conflict
                });

            Assert.True(
                firstResponse.StatusCode == HttpStatusCode.NoContent ||
                secondResponse.StatusCode == HttpStatusCode.NoContent);

            var activeKeys = await GetActiveKeysAsync();

            Assert.Equal(5, activeKeys.Count);

            // The final catalog must match one complete selection.
            Assert.True(
                activeKeys.ToHashSet().SetEquals(firstSelection) ||
                activeKeys.ToHashSet().SetEquals(secondSelection));
        }
        finally
        {
            // Restore the original selection and remove the test avatars.
            using var restore = await SaveAsync(
                originalKeys,
                [firstAvatar.Key, secondAvatar.Key]);

            restore.EnsureSuccessStatusCode();
        }
    }
}
