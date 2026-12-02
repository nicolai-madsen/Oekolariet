using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Oekolariet.Domain.Media;
using Oekolariet.Shared.Media;

namespace Oekolariet.Api.Tests;

// API tests for uploading and getting images (Azure 50, US14, openapi.yaml /media)
[Collection("ApiTests")]
public sealed class MediaApiTests(ApiTestFixture fixture)
{
    // The first 8 bytes of every PNG file (the "magic number" ImageFileValidator looks for)
    private static readonly byte[] PngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x00 };


    // The first bytes of a JPEG file (used as "image B" in the replace test)
    private static readonly byte[] JpegBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x00, 0x00, 0x00 };

    // Builds a multipart form with one file in the field "file", like a browser upload
    private static MultipartFormDataContent CreateUpload(byte[] bytes, string fileName, string contentType)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        var form = new MultipartFormDataContent();
        form.Add(file, "file", fileName);
        return form;
    }


    // Uploads an image as the logged-in editor and returns the MediaDto from the answer
    private async Task<MediaDto> UploadAsync(byte[] bytes, string fileName, string contentType)
    {
        using var form = CreateUpload(bytes, fileName, contentType);
        using var response = await fixture.EditorClient.PostAsync("/api/v1/media", form);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var dto = await response.Content.ReadFromJsonAsync<MediaDto>();
        Assert.NotNull(dto);
        return dto;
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


    [Fact]
    public async Task Upload_Png_ReturnsCreatedWithMediaDto()
    {
        using var form = CreateUpload(PngBytes, "billede.png", "image/png");

        using var response = await fixture.EditorClient.PostAsync("/api/v1/media", form);

        // 201 + Location points to the new image, and the type comes from the bytes
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<MediaDto>();
        Assert.NotNull(dto);
        Assert.Equal("image/png", dto.ContentType);
        Assert.Equal(PngBytes.Length, dto.SizeBytes);
        Assert.Equal($"/api/v1/media/{dto.Id}", dto.Url);
        Assert.Equal(dto.Url, response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Get_UploadedImage_ReturnsSameBytesWithoutLogin()
    {
        var dto = await UploadAsync(PngBytes, "billede.png", "image/png");

        // Client has no token: guests must be able to see the images
        using var response = await fixture.Client.GetAsync(dto.Url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngBytes, await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Get_UnknownId_ReturnsNotFound()
    {
        using var response = await fixture.Client.GetAsync($"/api/v1/media/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // The size decides the answer: empty = 400, more than 5 MB = 413
    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(ImageFileValidator.MaxSizeBytes + 1, HttpStatusCode.RequestEntityTooLarge)]
    public async Task Upload_WrongSize_ReturnsError(long size, HttpStatusCode expected)
    {
        // A file of the given size that starts like a PNG
        var bytes = new byte[size];
        if (size > 0)
        {
            Array.Copy(PngBytes, bytes, PngBytes.Length);
        }
        using var form = CreateUpload(bytes, "billede.png", "image/png");

        using var response = await fixture.EditorClient.PostAsync("/api/v1/media", form);

        Assert.Equal(expected, response.StatusCode);
    }

    // Mona's acceptance test (6.4): replacing image A with B gives B a new id,
    // and A can still be fetched, so older exhibition versions keep their image
    [Fact]
    public async Task ReplaceImage_OldAndNewImageCanBothBeFetched()
    {
        var imageA = await UploadAsync(PngBytes, "a.png", "image/png");
        var imageB = await UploadAsync(JpegBytes, "b.jpg", "image/jpeg");

        Assert.NotEqual(imageA.Id, imageB.Id);

        var bytesA = await fixture.Client.GetByteArrayAsync(imageA.Url);
        var bytesB = await fixture.Client.GetByteArrayAsync(imageB.Url);
        Assert.Equal(PngBytes, bytesA);
        Assert.Equal(JpegBytes, bytesB);
    }
}
