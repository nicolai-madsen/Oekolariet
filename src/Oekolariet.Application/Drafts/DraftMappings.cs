using Oekolariet.Application.Common.Mapping;
using Oekolariet.Domain.Aggregates.Drafts;
using Oekolariet.Domain.Content;
using Oekolariet.Shared.Drafts;
using Oekolariet.Shared.Games;
using Oekolariet.Shared.Exhibitions;
using Oekolariet.Application.Common.Errors;


namespace Oekolariet.Application.Drafts;

// Converts a Draft object to a DraftDto object.

// The mapping is done in a separate static class to keep the CreateDraftHandler class focused on its main responsibility of handling the creation of drafts.
// This separation of concerns (SRP, WOHOO) makes the code easier to read and maintain.
internal static class DraftMappings
{
    public static DraftDto ToDto(this Draft draft) =>
        new(
            draft.ExhibitionId,
            draft.BasedOnVersionId,
            draft.UpdatedAt,
            draft.UpdatedBy,
            draft.Content.Theme.ToDto(), // From ContentMappings
            draft.Content.Pages.ToDtos(), // FRom ContentMappings
            draft.Content.Tiles.ToDtos(), // From ContentMappings
            draft.Content.Game.ToEditorDto());

    // DTO for the body & RowVersion for the ETag header.
    public static DraftWithVersion ToResult(this Draft draft) => new(draft.ToDto(), draft.RowVersion);

    // Editor version WITH CorrectCategoryId + Explanation, used for editing the game in the draft.
    // Deliberately named ToEditorDto to try and avoid confusion with the regular ToDto mapping for games, which is for the guest.
    private static SortingEditorGameDto ToEditorDto(this SortingGame game) =>
        new(
            game.Title,
            game.Intro,
            game.DurationSeconds,
            game.Categories.Select(c => c.ToDto()).ToList(),
            game.Items.Select(i => new EditorItemDto(
                i.Id,
                i.Name,
                i.MediaId,
                i.CorrectCategoryId,
                i.Explanation)
            {
                IsSelectedForQuiz = i.IsSelectedForQuiz
            }).ToList());

    // Handles DTO --> Domain conversion for the DraftDto back to a Draft object.
    // Only the content is mapped. ExhibitionId, BasedOnVersionId, UpdatedAt and UpdatedBy are readonly, according to api spec, so the server decides them.
    // Method is the entry point for converting a DraftDto to a Draft object.
    // All other private methods are helper methods for converting the nested objects within the DraftDto.
    public static ExhibitionContent ToContent(this DraftDto dto) =>
        new(
            dto.Theme.ToDomain(),
            dto.Pages.Select(p => p.ToDomain()).ToList(),
            dto.Tiles.Select(t => t.ToDomain()).ToList(),
            dto.Game.ToDomain());

    // Weird arrow syntax is an expression-bodied member, which is basically just { return ...; }
    private static Theme ToDomain(this ThemeDto theme) => new Theme(
        theme.PrimaryColor,
        theme.SecondaryColor,
        theme.FontFamily,
        theme.LogoMediaId,
        theme.BackgroundMediaId
    );

    // Methods are called the same; "ToDomain". This is called overloading and the compiler knows which one to call based on the type of the argument.
    private static Page ToDomain(this PageDto page) => new
        (page.Id, page.Order, ParseEnum<PageLayout>(page.Layout, "layout"), page.Title, page.Body, page.MediaId);

    private static Tile ToDomain(this TileDto tile) =>
        new(tile.Key, tile.ParentKey, tile.Order, tile.Title, tile.Body, tile.MediaId, tile.VideoId);

    // EditorGameDto is polymorphic, so we switch on which family member it actually is.
    private static SortingGame ToDomain(this EditorGameDto game) => game switch
    {
        SortingEditorGameDto s => new SortingGame(
            Title: s.Title,
            Intro: s.Intro,
            DurationSeconds: s.DurationSeconds,
            Categories: s.Categories.Select(c => new Category(c.Id, c.Name, c.MediaId)).ToList(),
            Items: s.Items.Select(i => new SortingItem(
                i.Id,
                i.Name,
                i.MediaId,
                i.CorrectCategoryId,
                i.Explanation)
            {
                IsSelectedForQuiz = i.IsSelectedForQuiz
            }).ToList()),
        _ => throw new ValidationException($"Ukendt spiltype: {game.GetType().Name}")
    };

    // DTO carry enums as strings (per the api spec), so we gotta parse them back.
    // IsDefined is needed because TryParse will happily accept "42" and turn it into (PageLayout)42, which is not what we want.
    // We want to throw an exception if the value is not a valid enum value.
    // T is a placeholder for Type. It allows us to write a method that works with any enum type.
    // It says; "T Must Be an Enum"
    private static T ParseEnum<T>(string value, string field) where T : struct, Enum
    {
        bool parsed = Enum.TryParse<T>(value, ignoreCase: true, out var result);

        if (parsed && Enum.IsDefined(result))
        {
            return result;

        }
        else
        {
            throw new ValidationException($"{value} er ikke en gyldig værdi for {field}");
        }
    }
}
