using System.Net;
using System.Net.Http.Json;
using Oekolariet.Shared.Auth;
using System.Net.Http.Headers;

namespace Oekolariet.Api.Tests;

[Collection("ApiTests")]
public sealed class LoginApiTests(ApiTestFixture fixture)
{
    [Theory]
    [InlineData("", "some-password", HttpStatusCode.BadRequest)]
    [InlineData("guest@example.test", "", HttpStatusCode.BadRequest)]
    [InlineData("unknown@example.test", "wrong-password", HttpStatusCode.Unauthorized)]
    [InlineData("admin@oekolariet.test", "wrong-password", HttpStatusCode.Unauthorized)]

    public async Task Login_WithInvalidCredentials_ReturnsExpectedStatus(
        string email, string password, HttpStatusCode expectedStatus)
    {
        var request = new LoginRequestDto(email, password);

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/v1/auth/login", request);

        Assert.Equal(expectedStatus, response.StatusCode);
    }


    [Fact]
    public async Task CreateDraft_WithChangedToken_ReturnsUnauthorized()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/draft";
        var validToken = fixture.EditorClient.DefaultRequestHeaders.Authorization!.Parameter!;

        // Change the first letter of the signature (the part after the last dot)
        var signatureStart = validToken.LastIndexOf('.') + 1;
        var newLetter = validToken[signatureStart] == 'A' ? 'B' : 'A';
        var changedToken = validToken.Substring(0, signatureStart) + newLetter + validToken.Substring(signatureStart + 1);

        using var changedResponse = await SendCreateDraftAsync(path, changedToken);
        using var validResponse = await SendCreateDraftAsync(path, validToken);

        // The real token still works, so the 401 can only come from the changed signature
        Assert.Equal(HttpStatusCode.Unauthorized, changedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, validResponse.StatusCode);
    }

    private async Task<HttpResponseMessage> SendCreateDraftAsync(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await fixture.Client.SendAsync(request);
    }

}
