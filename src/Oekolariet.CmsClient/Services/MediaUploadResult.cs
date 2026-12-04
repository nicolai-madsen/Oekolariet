using Oekolariet.Shared.Media;

namespace Oekolariet.CmsClient.Services;

// The answer from an upload: either the new image (Media) or a Danish error message for the editor
public sealed record MediaUploadResult(MediaDto? Media, string? ErrorMessage)
{
    public bool IsSuccess
    {
        get { return Media != null; }
    }
}
