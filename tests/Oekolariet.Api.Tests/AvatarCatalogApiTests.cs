using System.Net;
using System.Net.Http.Json;
using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Api.Tests;

[Collection("ApiTests")]
public sealed class AvatarCatalogApiTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task GetAvatarCatalog_WithoutLogin_ReturnsUnauthorized()
    {
        using var response = await fixture.Client.GetAsync("/api/v1/avatars/catalog");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAvatarCatalog_AsEditor_ReturnsSelectedFirstAndExcludesDeleted()
    {
        // Use separate avatars so the five seeded guest choices are preserved.
        var deselected = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}", "/images/deselected.png");

        var deleted = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}", "/images/deleted.png");

        deleted.RemoveFromCatalog();

        await fixture.AddAvatarsAsync(deselected, deleted);

        using var response = await fixture.EditorClient.GetAsync("/api/v1/avatars/catalog");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var catalog = await response.Content.ReadFromJsonAsync<List<AvatarCatalogEntryDto>>();
        Assert.NotNull(catalog);

        Assert.Contains(catalog, avatar => avatar.Key == "odder" && avatar.IsActive);

        var entry = Assert.Single(catalog, avatar => avatar.Key == deselected.Key);
        Assert.False(entry.IsActive);
        Assert.Equal(deselected.ImageUrl, entry.ImageUrl);

        Assert.DoesNotContain(catalog, avatar => avatar.Key == deleted.Key);

        var lastSelected = catalog.FindLastIndex(avatar => avatar.IsActive);
        var firstDeselected = catalog.FindIndex(avatar => !avatar.IsActive);
        Assert.True(lastSelected < firstDeselected);
    }
}
