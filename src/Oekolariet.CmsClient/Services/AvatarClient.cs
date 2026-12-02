using System.Net.Http.Json;
using Oekolariet.Shared.Games;

namespace Oekolariet.CmsClient.Services;

public sealed class AvatarClient(HttpClient http)
{
    public async Task<List<AvatarCatalogItemDto>> GetCatalogAsync(
        CancellationToken ct = default)
    {
        return await http.GetFromJsonAsync<List<AvatarCatalogItemDto>>(
            "api/v1/avatars", ct)
            ?? throw new InvalidOperationException("The API returned no avatar catalog.");
    }
}
