using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Oekolariet.Shared.Drafts;
using Oekolariet.Shared.Exhibitions;

namespace Oekolariet.CmsClient.Services;

// Class is the only, in the CMS, that knows the draft URLs
public sealed class DraftClient(HttpClient http)
{
    // Method returns null if an exhibition has no draft (which is a valid state, not an error)
    public async Task<DraftWithETag?> GetAsync(Guid exhibitionId, CancellationToken ct = default)
    {
        // "using" is IDispoable, so the data is removed from memory, when its done being used.
        using var response = await http.GetAsync($"api/v1/exhibitions/{exhibitionId}/draft", ct); 

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode(); // throw an exception if the response's status code is not a success status code.

        return await ReadDraftWithETagAsync(response, ct);
    }

    // POST creates a draft as a copy of the active version (will just be empty, if there isnt a version to copy from)
    public async Task<DraftWithETag> CreateAsync(Guid exhibitionId, CancellationToken ct = default) // return type is not nullable here, cuz' a succesfull POST can ONLY return a draft.
    {
        using var response = await http.PostAsync($"api/v1/exhibitions/{exhibitionId}/draft", content: null, ct);

        response.EnsureSuccessStatusCode();

        return await ReadDraftWithETagAsync(response, ct);
    }

    // PUT replaces the whole draft content. The API returns the saved draft.
    // PUT needs If-Match, so we build the request ourselves (PutAsJsonAsync can't set headers)
    public async Task<DraftWithETag> ReplaceAsync(DraftDto draft, EntityTagHeaderValue etag, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"api/v1/exhibitions/{draft.ExhibitionId}/draft")
        {
            Content = JsonContent.Create(draft)
        };

        request.Headers.IfMatch.Add(etag);

        using var response = await http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
            throw new HttpRequestException(problem?.Detail ?? "Ugyldig forespørgsel", null, HttpStatusCode.BadRequest);
        }

        response.EnsureSuccessStatusCode(); // Throws HttpRequestException on non-200 codes, like 412, which the page catches.

        return await ReadDraftWithETagAsync(response, ct);
    }

    // POST /publish turns the draft into a new live version (and the draft is then removed)
    public async Task<VersionSummaryDto> PublishAsync(Guid exhibitionId, EntityTagHeaderValue etag, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/v1/exhibitions/{exhibitionId}/draft/publish");
        request.Headers.IfMatch.Add(etag);

        using var response = await http.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<VersionSummaryDto>(ct)
            ?? throw new InvalidOperationException("The API returned 201 without a version.");
    }

    // DELETE discards the draft. The active version remains untouched.
    // Returns false if the draft is already gone.
    public async Task<bool> DiscardAsync(Guid exhibitionId, CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync($"api/v1/exhibitions/{exhibitionId}/draft", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        response.EnsureSuccessStatusCode();
        return true;
    }

    // Used by: Get(), Create() and Replace().
    // The response body becomes the DraftDto and the Header becomes ETag.
    private static async Task<DraftWithETag> ReadDraftWithETagAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var draft = await response.Content.ReadFromJsonAsync<DraftDto>(ct)
            ?? throw new InvalidOperationException("The API returned no draft.");

        var etag = response.Headers.ETag
            ?? throw new InvalidOperationException("The API returned no ETag. Is ETag exposed in CORS?");

        return new DraftWithETag(draft, etag);
    }
}

// ProblemDetails as a record , so we can deserialize the API's ProblemDetails JSON into it. And not have to use Microsoft.AspNetCore.Mvc.ProblemDetails for just this.
internal sealed record ProblemResponse(string? Detail);
