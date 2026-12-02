using Oekolariet.Application.Common;
using Oekolariet.Application.Common.Errors;

namespace Oekolariet.Application.Avatars;

public sealed class SaveAvatarSelectionHandler(
    IAvatarRepository avatars,
    IUnitOfWork unitOfWork)
{
    private const int RequiredAvatarCount = 5;

    public async Task HandleAsync(
        IReadOnlyCollection<string>? avatarKeys,
        CancellationToken ct)
    {
        if (avatarKeys is null || avatarKeys.Count != RequiredAvatarCount)
        {
            throw new ValidationException(ApplicationErrorMessages.FiveDifferentAvatarsRequired);
        }

        var selectedKeys = avatarKeys.ToHashSet(StringComparer.Ordinal);

        if (selectedKeys.Count != RequiredAvatarCount || selectedKeys.Any(string.IsNullOrWhiteSpace))
        {
            throw new ValidationException(ApplicationErrorMessages.FiveDifferentAvatarsRequired);
        }

        var catalog = await avatars.GetAllForUpdateAsync(ct);

        if (!selectedKeys.IsSubsetOf(catalog.Select(avatar => avatar.Key)))
        {
            throw new ValidationException(ApplicationErrorMessages.SelectedAvatarMissing);
        }

        foreach (var avatar in catalog)
        {
            avatar.SetActive(selectedKeys.Contains(avatar.Key));
        }

        await unitOfWork.SaveChangesAsync(ct);
    }
}
