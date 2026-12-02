namespace Oekolariet.Shared.Games;

public sealed record AvatarCatalogItemDto(
    string Key,
    string Name,
    string ImageUrl,
    bool IsActive);
