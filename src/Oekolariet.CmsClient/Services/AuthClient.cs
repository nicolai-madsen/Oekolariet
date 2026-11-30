using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Oekolariet.Shared.Auth;

namespace Oekolariet.CmsClient.Services;

// Class is the only, in the CMS, that knows the login URL and holds the token
public sealed class AuthClient(HttpClient http)
{
    // The token is only kept in memory (not localStorage), so it is gone when the page is reloaded
    private string? _accessToken;

    // The email of the editor who is logged in (null if nobody is logged in)
    public string? Email { get; private set; }

    // True when we have a token
    public bool IsLoggedIn
    {
        get { return _accessToken != null; }
    }

    // Returns true if the login worked, false if the email or password was wrong (401)
    public async Task<bool> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var request = new LoginRequestDto(email, password);

        using var response = await http.PostAsJsonAsync("api/v1/auth/login", request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return false;
        }

        response.EnsureSuccessStatusCode(); // throw an exception if the response's status code is not a success status code.

        var login = await response.Content.ReadFromJsonAsync<LoginResponseDto>(ct)
            ?? throw new InvalidOperationException("The API returned 200 without a token.");

        _accessToken = login.AccessToken;
        Email = email;

        // The HttpClient is shared with DraftClient, so from now on every request sends "Authorization: Bearer <token>"
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

        return true;
    }

    // Forget the token, so the next requests are sent without it
    public void Logout()
    {
        _accessToken = null;
        Email = null;
        http.DefaultRequestHeaders.Authorization = null;
    }
}
