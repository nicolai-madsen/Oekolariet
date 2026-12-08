using System.Net;
using System.Net.Http.Json;
using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Shared.Games;

namespace Oekolariet.Api.Tests;

[Collection("ApiTests")]
public sealed class AvatarApiTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task GetActiveAvatars_WithoutLogin_ReturnsTheFiveSeededAvatars()
    {
        using var response = await fixture.Client.GetAsync("/api/v1/avatars");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var avatars = await response.Content.ReadFromJsonAsync<List<AvatarDto>>();
        Assert.NotNull(avatars);

        string[] expectedKeys = ["egern", "froe", "graevling", "odder", "pindsvin"];
        Assert.Equal(expectedKeys, avatars.Select(avatar => avatar.Key));
        Assert.All(avatars, avatar =>
            Assert.False(string.IsNullOrWhiteSpace(avatar.ImageUrl)));
    }

    [Fact]
    public async Task GetActiveAvatars_ExcludesDeselectedAndDeletedAvatars()
    {
        var deselected = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}", "/images/deselected.png");

        var deleted = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}", "/images/deleted.png");

        // Cover both removing a checkmark and removing an avatar from the catalog.
        deselected.SetSelected(true);
        deselected.SetSelected(false);

        deleted.SetSelected(true);
        deleted.RemoveFromCatalog();

        await fixture.AddAvatarsAsync(deselected, deleted);

        using var response = await fixture.Client.GetAsync("/api/v1/avatars");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var avatars = await response.Content.ReadFromJsonAsync<List<AvatarDto>>();
        Assert.NotNull(avatars);

        Assert.Contains(avatars, avatar => avatar.Key == "odder");
        Assert.DoesNotContain(avatars, avatar => avatar.Key == deselected.Key);
        Assert.DoesNotContain(avatars, avatar => avatar.Key == deleted.Key);
    }
}
