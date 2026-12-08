using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.JSInterop;
using Oekolariet.Shared.Auth;

namespace Oekolariet.CmsClient.Services;

// Class is the only, in the CMS, that knows the login URL and holds the token
public sealed class AuthClient
{
    // Names of the values we save in the browser's sessionStorage
    private const string TokenKey = "cms.token";
    private const string EmailKey = "cms.email";
    private const string ExpiresAtKey = "cms.expiresAt";

    private readonly HttpClient _http;
    private readonly IJSInProcessRuntime _js;  // Calls JavaScript in the browser (here: sessionStorage)

    // The token is also kept in sessionStorage, so it survives F5 but is gone when the tab is closed
    private string? _accessToken;

    // Reads a saved login from sessionStorage, so the editor is still logged in after F5
    public AuthClient(HttpClient http, IJSRuntime js)
    {
        _http = http;
        _js = (IJSInProcessRuntime)js;

        var token = _js.Invoke<string?>("sessionStorage.getItem", TokenKey);
        var expiresAtText = _js.Invoke<string?>("sessionStorage.getItem", ExpiresAtKey);

        if (string.IsNullOrWhiteSpace(token)
            || !DateTimeOffset.TryParse(
                expiresAtText,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var expiresAt)
            || expiresAt <= DateTimeOffset.UtcNow)
        {
            Logout();
            return;
        }

        _accessToken = token;
        Email = _js.Invoke<string?>("sessionStorage.getItem", EmailKey);
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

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

        using var response = await _http.PostAsJsonAsync("api/v1/auth/login", request, ct);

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
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

        // Save the login in sessionStorage, so it is still there after F5
        _js.InvokeVoid("sessionStorage.setItem", TokenKey, _accessToken);
        _js.InvokeVoid("sessionStorage.setItem", EmailKey, email);
        _js.InvokeVoid("sessionStorage.setItem", ExpiresAtKey, login.ExpiresAt.ToString("O", CultureInfo.InvariantCulture));

        return true;
    }

    // Forget the token, also in sessionStorage, so F5 does not log the editor in again
    public void Logout()
    {
        _accessToken = null;
        Email = null;
        _js.InvokeVoid("sessionStorage.removeItem", TokenKey);
        _js.InvokeVoid("sessionStorage.removeItem", EmailKey);
        _js.InvokeVoid("sessionStorage.removeItem", ExpiresAtKey);
        _http.DefaultRequestHeaders.Authorization = null;
    }
}
