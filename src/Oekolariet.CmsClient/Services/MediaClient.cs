using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Oekolariet.Shared.Media;

namespace Oekolariet.CmsClient.Services;

// Class is the only, in the CMS, that knows the media URLs
public sealed class MediaClient(HttpClient http)
{
    // Uploads one image as a form field called "file" (openapi.yaml)
    public async Task<MediaUploadResult> UploadAsync(Stream file, string fileName, string contentType, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        using var fileContent = new StreamContent(file);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrEmpty(contentType) ? "application/octet-stream" : contentType); // the API checks the bytes anyway
        form.Add(fileContent, "file", fileName);

        try
        {
            using var response = await http.PostAsync("api/v1/media", form, ct);

            if (response.IsSuccessStatusCode)
            {
                var media = await response.Content.ReadFromJsonAsync<MediaDto>(ct)
                    ?? throw new InvalidOperationException("The API returned 201 without a media file.");
                return new MediaUploadResult(media, null);
            }

            return new MediaUploadResult(null, GetErrorMessage(response.StatusCode));
        }
        catch (HttpRequestException)
        {
            // The API is not running or the network is down
            return new MediaUploadResult(null, "Kunne ikke få forbindelse til serveren. Prøv igen.");
        }
    }

    // MediaDto.Url is relative (/api/v1/media/{id}), but the API is on another address than the CMS
    public string GetImageUrl(Guid mediaId)
    {
        return new Uri(http.BaseAddress!, $"api/v1/media/{mediaId}").ToString();
    }

    // Danish messages the editor can understand (US14)
    private static string GetErrorMessage(HttpStatusCode status)
    {
        if (status == HttpStatusCode.RequestEntityTooLarge)
        {
            return "Billedet må højst være 5 MB.";
        }

        if (status == HttpStatusCode.UnsupportedMediaType)
        {
            return "Filen skal være PNG, JPEG eller WebP.";
        }

        if (status == HttpStatusCode.BadRequest)
        {
            return "Filen er tom.";
        }

        if (status == HttpStatusCode.Unauthorized)
        {
            return "Dit login er udløbet. Log ind igen.";
        }

        return "Billedet kunne ikke uploades. Prøv igen.";
    }
}
