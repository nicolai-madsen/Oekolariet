using Oekolariet.Application.Common.Mapping;
using Oekolariet.Domain.Aggregates.Drafts;
using Oekolariet.Domain.Content;
using Oekolariet.Shared.Drafts;
using Oekolariet.Shared.Games;
using Oekolariet.Shared.Exhibitions;

namespace Oekolariet.Application.Drafts;

// Converts a Draft object to a DraftDto object.

// The mapping is done in a separate static class to keep the CreateDraftHandler class focused on its main responsibility of handling the creation of drafts.
// This separation of concerns (SRP, WOHOO) makes the code easier to read and maintain.
internal static class DraftMappings
{
    public static DraftDto ToDto(this Draft draft) =>
        new (
            draft.ExhibitionId,
            draft.BasedOnVersionId,
            draft.UpdatedAt,
            draft.UpdatedBy,
            draft.Content.Theme.ToDto(), // From ContentMappings
            draft.Content.Pages.ToDtos(), // FRom ContentMappings
            draft.Content.Tiles.ToDtos(), // From ContentMappings
            draft.Content.Game.ToEditorDto());

    // Editor version WITH CorrectCategoryId + Explanation, used for editing the game in the draft.
    // Deliberately named ToEditorDto to try and avoid confusion with the regular ToDto mapping for games, which is for the guest.
    private static SortingEditorGameDto ToEditorDto(this SortingGame game) =>
        new(
            game.Title,
            game.Intro,
            game.DurationSeconds,
            game.Categories.Select(c => c.ToDto()).ToList(),
            game.Items.Select(i => new EditorItemDto(i.Id, i.Name, i.MediaId, i.CorrectCategoryId, i.Explanation)).ToList());

    private static ExhibitionContent ToContent(this DraftDto dto) =>
        new(
            dto.Theme.ToDomain(),
            dto.Pages.Select(p => p.ToDomain()).ToList(),
            dto.Tiles.Select(t => t.ToDomain()).ToList(),
            dto.Game.ToDomain());

    private static Theme ToDomain(this ThemeDto theme) => new Theme(
        theme.PrimaryColor,
        theme.SecondaryColor,
        theme.FontFamily,
        theme.LogoMediaId,
        theme.BackgroundMediaId
    );

    private static Page ToDomain(this PageDto page) => new
        (page.Id, page.Order, ParseEnum<PageLayout>(page.Layout, "layout"), page.Title, page.Body, page.MediaId);

    private static Tile ToDomain(this TileDto tile) => new Tile(
        new(ParseEnum<TileType>(tile.Type, "type"), tile.Title, tile.MediaId);

    private static SortingGame ToDomain(this EditorGameDto game) => game switch
    {
        SortingEditorGameDto s => new SortingGame(
            s.Intro,
            s.Title,
            s.DurationSeconds,
            s.Categories.Select(c => new Category(c.Id, c.Name, c.MediaId)).ToList(),
            s.Items.Select(i => new SortingItem(i.Id, i.Name, i.MediaId, i.CorrectCategoryId, i.Explanation)).ToList()),
        _ => throw new ArgumentException($"Ukendt spiltype: {game.GetType().Name}")
    };

    private static T ParseEnum<T>(string value, string field) where T : struct, Enum
        Enum.TryParse<T>(value, ignoreCase: true, out var result) && Enum.IsDefined(result))
        ? result
        : throw new ArgumentException($"{value} er ikke en gyldig værdi for {field}");
}
