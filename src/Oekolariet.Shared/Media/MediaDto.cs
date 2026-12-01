namespace Oekolariet.Shared.Media;

// What the API sends back after an image upload (openapi.yaml: MediaDto)
// Url is where the image can be fetched, e.g. /api/v1/media/{id}
public sealed record MediaDto(Guid Id, string ContentType, long SizeBytes, string Url);
