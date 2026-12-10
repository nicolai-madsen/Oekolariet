using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Oekolariet.Domain.Aggregates.Avatars;
using Oekolariet.Shared.Games;
using Oekolariet.Shared.Media;

namespace Oekolariet.Api.Tests;

[Collection("ApiTests")]
public sealed class CreateAvatarApiTests(ApiTestFixture fixture)
{
    private const string CatalogPath = "/api/v1/avatars/catalog";

    [Fact]
    public async Task CreateAvatar_WithUploadedImage_AddsUncheckedAvatarToCatalog()
    {
        // Upload a one-pixel PNG through the same endpoint used by ImagePicker.
        var bytes = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aYZkAAAAASUVORK5CYII=");

        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "avatar.png");

        using var uploadResponse = await fixture.EditorClient.PostAsync(
            "/api/v1/media", form);

        Assert.Equal(HttpStatusCode.Created, uploadResponse.StatusCode);
        var media = await uploadResponse.Content.ReadFromJsonAsync<MediaDto>();
        Assert.NotNull(media);

        using var response = await fixture.EditorClient.PostAsJsonAsync(
            CatalogPath, new CreateAvatarRequest(media.Id));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<AvatarCatalogEntryDto>();
        Assert.NotNull(created);
        Assert.False(string.IsNullOrWhiteSpace(created.Key));
        Assert.False(created.IsActive);
        Assert.Equal(media.Url, created.ImageUrl);

        // Verify that the Location header points to the created avatar.
        var location = response.Headers.Location;

        Assert.NotNull(location);

        Assert.EndsWith(
            $"{CatalogPath}/{created.Key}",
            location.ToString());

        // Verify that the created avatar can be retrieved.
        using var locationResponse =
            await fixture.EditorClient.GetAsync(location);

        Assert.Equal(HttpStatusCode.OK, locationResponse.StatusCode);

        var retrieved = await locationResponse.Content
            .ReadFromJsonAsync<AvatarCatalogEntryDto>();

        Assert.Equal(created, retrieved);

        var catalog = await fixture.EditorClient
            .GetFromJsonAsync<List<AvatarCatalogEntryDto>>(CatalogPath);

        Assert.NotNull(catalog);
        Assert.Contains(created, catalog);

        var guestAvatars = await fixture.Client
            .GetFromJsonAsync<List<AvatarDto>>("/api/v1/avatars");

        Assert.NotNull(guestAvatars);
        Assert.DoesNotContain(guestAvatars, avatar => avatar.Key == created.Key);
    }

    [Fact]
    public async Task CreateAvatar_WithoutLogin_ReturnsUnauthorized()
    {
        using var response = await fixture.Client.PostAsJsonAsync(
            CatalogPath, new CreateAvatarRequest(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateAvatar_WithoutMediaId_ReturnsBadRequest()
    {
        using var response = await fixture.EditorClient.PostAsJsonAsync(
            CatalogPath, new CreateAvatarRequest(Guid.Empty));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAvatar_WithUnknownMediaId_ReturnsNotFound()
    {
        using var response = await fixture.EditorClient.PostAsJsonAsync(
            CatalogPath, new CreateAvatarRequest(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCatalogAvatar_WithUnknownKey_ReturnsNotFound()
    {
        using var response = await fixture.EditorClient.GetAsync(
            $"/api/v1/avatars/catalog/{Guid.NewGuid():N}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCatalogAvatar_WithoutLogin_ReturnsUnauthorized()
    {
        using var response = await fixture.Client.GetAsync(
            "/api/v1/avatars/catalog/odder");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCatalogAvatar_WhenDeleted_ReturnsNotFound()
    {
        var avatar = Avatar.CreateForCatalog(
            $"test-{Guid.NewGuid():N}",
            "/images/deleted.png");

        avatar.RemoveFromCatalog();

        await fixture.AddAvatarsAsync(avatar);

        using var response = await fixture.EditorClient.GetAsync(
            $"/api/v1/avatars/catalog/{avatar.Key}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
