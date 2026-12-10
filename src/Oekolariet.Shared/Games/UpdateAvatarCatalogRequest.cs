namespace Oekolariet.Shared.Games;

// SelectedKeys contains the complete selection after the editor's changes.
// DeletedKeys contains only the avatars the editor wants to remove.
public sealed record UpdateAvatarCatalogRequest(
    List<string> SelectedKeys,
    List<string> DeletedKeys);
