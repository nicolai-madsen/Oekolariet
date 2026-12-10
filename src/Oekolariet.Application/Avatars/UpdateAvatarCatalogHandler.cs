using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Shared.Games;

namespace Oekolariet.Application.Avatars;

public sealed class UpdateAvatarCatalogHandler(
    IAvatarRepository avatars,
    IUnitOfWork unitOfWork,
    IAvatarCatalogTransaction transaction)
{
    private const int RequiredAvatarCount = 5;

    public async Task HandleAsync(
        UpdateAvatarCatalogRequest request,
        CancellationToken ct)
    {
        // Validate that exactly five different avatars are selected.
        if (request.SelectedKeys is null ||
            request.SelectedKeys.Count != RequiredAvatarCount ||
            request.SelectedKeys.Any(string.IsNullOrWhiteSpace))
        {
            throw new ValidationException(
                "Vælg præcis fem forskellige avatarer.");
        }

        var selectedKeys = request.SelectedKeys
            .ToHashSet(StringComparer.Ordinal);

        if (selectedKeys.Count != RequiredAvatarCount)
        {
            throw new ValidationException(
                "Vælg præcis fem forskellige avatarer.");
        }

        // Validate the list of avatars marked for deletion.
        if (request.DeletedKeys is null ||
            request.DeletedKeys.Any(string.IsNullOrWhiteSpace))
        {
            throw new ValidationException(
                "Listen over avatarer til sletning er ugyldig.");
        }

        var deletedKeys = request.DeletedKeys
            .ToHashSet(StringComparer.Ordinal);

        if (selectedKeys.Overlaps(deletedKeys))
        {
            throw new ValidationException(
                "En avatar kan ikke både være valgt og slettet.");
        }

        // Read, validate and update the catalog in one transaction.
        await transaction.ExecuteAsync(async token =>
        {
            var catalog = (await avatars.GetAllAsync(token))
                .ToDictionary(
                    avatar => avatar.Key,
                    StringComparer.Ordinal);

            // Selected avatars must exist and must not be deleted.
            foreach (var key in selectedKeys)
            {
                if (!catalog.TryGetValue(key, out var avatar) ||
                    avatar.IsDeleted)
                {
                    throw new ConflictException(
                        "En valgt avatar findes ikke længere i kataloget. " +
                        "Genindlæs kataloget og vælg igen.");
                }
            }

            // All avatars marked for deletion must exist.
            foreach (var key in deletedKeys)
            {
                if (!catalog.ContainsKey(key))
                {
                    throw new ConflictException(
                        "En avatar til sletning findes ikke i kataloget. " +
                        "Genindlæs kataloget og prøv igen.");
                }
            }

            foreach (var avatar in catalog.Values)
            {
                // A repeated save may include an already deleted avatar.
                if (avatar.IsDeleted)
                {
                    continue;
                }

                if (deletedKeys.Contains(avatar.Key))
                {
                    avatar.RemoveFromCatalog();
                }
                else
                {
                    avatar.SetSelected(
                        selectedKeys.Contains(avatar.Key));
                }
            }

            // Persist all catalog changes together.
            await unitOfWork.SaveChangesAsync(token);

        }, ct);
    }
}
