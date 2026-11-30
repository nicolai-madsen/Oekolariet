using System.Net;
using System.Net.Http.Json;
using Oekolariet.Shared.Auth;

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

}
