using System.Net.Http.Json;
using Oekolariet.Shared.Exhibitions;

namespace Oekolariet.GuestClient.Services;

// The only class in the GuestClient that knows the exhibition and media URLs (same idea as DraftClient in the CMS).
// Every guest page uses it, so they load data and set the theme the same way.
public sealed class ExhibitionClient(HttpClient http, IConfiguration configuration)
{
    // Returns null if ExhibitionId is missing in wwwroot/appsettings.json.
    // Throws HttpRequestException if the API can't be reached (the page shows its error message).
    public async Task<ActiveVersionDto?> GetActiveVersionAsync(CancellationToken ct = default)
    {
        var exhibitionId = configuration["ExhibitionId"];

        if (string.IsNullOrWhiteSpace(exhibitionId))
        {
            return null;
        }

        return await http.GetFromJsonAsync<ActiveVersionDto>(
            $"api/v1/exhibitions/{exhibitionId}/active-version", ct);
    }

    // The API runs on another port than the GuestClient, so we build the full URL from BaseAddress
    public string MediaUrl(Guid mediaId) =>
        new Uri(http.BaseAddress!, $"api/v1/media/{mediaId}").ToString();

    // The theme as CSS variables on the page's <main>. All children inherit them (font, text colours, background).
    public string PageStyle(ThemeDto theme)
    {
        var style = $"--font-family: {theme.FontFamily}; " +
                    $"--primary: {theme.PrimaryColor}; " +
                    $"--secondary: {theme.SecondaryColor};";

        if (theme.BackgroundMediaId is { } id)
        {
            style += $" background-image: url('{MediaUrl(id)}');";
        }

        return style;
    }
}
