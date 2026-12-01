using System.Net;
using System.Net.Http.Headers;

namespace Oekolariet.Api.Tests;

// API tests for uploading and getting images (Azure 50, US14, openapi.yaml /media)
[Collection("ApiTests")]
public sealed class MediaApiTests(ApiTestFixture fixture)
{
    // The first 8 bytes of every PNG file (the "magic number" ImageFileValidator looks for)
    private static readonly byte[] PngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x00 };

    // Builds a multipart form with one file in the field "file", like a browser upload
    private static MultipartFormDataContent CreateUpload(byte[] bytes, string fileName, string contentType)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        var form = new MultipartFormDataContent();
        form.Add(file, "file", fileName);
        return form;
    }

    [Fact]
    public async Task Upload_WithoutLogin_ReturnsUnauthorized()
    {
        // Client has no token, so default deny must stop it
        using var form = CreateUpload(PngBytes, "billede.png", "image/png");

        using var response = await fixture.Client.PostAsync("/api/v1/media", form);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Upload_TextFile_ReturnsUnsupportedMediaType()
    {
        // A text file is not PNG, JPEG or WebP, so the API must say 415 (openapi.yaml)
        byte[] textBytes = System.Text.Encoding.UTF8.GetBytes("Det her er ikke et billede");
        using var form = CreateUpload(textBytes, "noter.txt", "text/plain");

        using var response = await fixture.EditorClient.PostAsync("/api/v1/media", form);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }
}
