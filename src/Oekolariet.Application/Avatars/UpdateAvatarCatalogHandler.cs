using Oekolariet.Application.Common.Errors;
using Oekolariet.Shared.Games;

namespace Oekolariet.Application.Avatars;

public sealed class UpdateAvatarCatalogHandler(IAvatarRepository avatars)
{
    private const int RequiredAvatarCount = 5;

    public async Task HandleAsync(UpdateAvatarCatalogRequest request, CancellationToken ct)
    {
        if (request.SelectedKeys is null ||
            request.SelectedKeys.Count != RequiredAvatarCount ||
            request.SelectedKeys.Any(string.IsNullOrWhiteSpace))
        {
            throw new ValidationException("Vælg præcis fem forskellige avatarer.");
        }

        var selectedKeys = request.SelectedKeys.ToHashSet(StringComparer.Ordinal);

        if (selectedKeys.Count != RequiredAvatarCount)
        {
            throw new ValidationException("Vælg præcis fem forskellige avatarer.");
        }

        if (request.DeletedKeys is null || request.DeletedKeys.Any(string.IsNullOrWhiteSpace))
        {
            throw new ValidationException("Listen over avatarer til sletning er ugyldig.");
        }

        var deletedKeys = request.DeletedKeys.ToHashSet(StringComparer.Ordinal);

        if (selectedKeys.Overlaps(deletedKeys))
        {
            throw new ValidationException("En avatar kan ikke både være valgt og slettet.");
        }

        await avatars.UpdateCatalogAsync(selectedKeys, deletedKeys, ct);
    }
}
