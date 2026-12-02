using System.Text.Json.Nodes;
using System.Text.Json;
using Oekolariet.Domain.Content;
using Oekolariet.Infrastructure.Converters;

namespace Oekolariet.Infrastructure.Tests;

// Tests the real ExhibitionContentJsonConverter (the one EF uses for the ContentJson column)
// against content that was stored before tiles got keys.
public class ExhibitionContentJsonConverterTests
{
    [Fact]
    public void Existing_content_json_with_type_Quiz_gets_key_quiz_and_keeps_title_and_mediaId()
    {
        var converter = new ExhibitionContentJsonConverter();
        var mediaId = Guid.NewGuid();

        // Start from valid ContentJson, so every other part (theme, pages, game) is correct
        var json = JsonNode.Parse(converter.ConvertToProviderTyped(ExhibitionContent.Empty))!;

        // Replace the tiles with one in the OLD format, as an existing draft or version would store it
        var tiles = json["tiles"]!.AsArray();
        tiles.Clear();
        tiles.Add(new JsonObject
        {
            ["type"] = "Quiz",
            ["title"] = "Sorteringsquizzen",
            ["mediaId"] = mediaId.ToString()
        });

        var content = converter.ConvertFromProviderTyped(json.ToJsonString());

        var quiz = Assert.Single(content.Tiles);
        Assert.Equal("quiz", quiz.Key);
        Assert.Equal("Sorteringsquizzen", quiz.Title);
        Assert.Equal(mediaId, quiz.MediaId);
    }

    // The old Tile allowed Title = null, so existing ContentJson can hold
    // an old-format tile with "title": null.
    [Fact]
    public void Existing_content_json_with_type_Quiz_and_null_title_gets_empty_title()
    {
        var converter = new ExhibitionContentJsonConverter();

        var json = JsonNode.Parse(converter.ConvertToProviderTyped(ExhibitionContent.Empty))!;
        var tiles = json["tiles"]!.AsArray();
        tiles.Clear();
        tiles.Add(new JsonObject
        {
            ["type"] = "Quiz",
            ["title"] = null
        });

        var content = converter.ConvertFromProviderTyped(json.ToJsonString());

        var quiz = Assert.Single(content.Tiles);
        Assert.Equal("quiz", quiz.Key);
        Assert.Equal(2, quiz.Order);
        Assert.Equal(string.Empty, quiz.Title);
    }

    // The new format (with "key") still requires a title
    [Fact]
    public void New_format_tile_with_null_title_is_rejected()
    {
        var converter = new ExhibitionContentJsonConverter();

        var json = JsonNode.Parse(converter.ConvertToProviderTyped(ExhibitionContent.Empty))!;
        var tiles = json["tiles"]!.AsArray();
        tiles.Clear();
        tiles.Add(new JsonObject
        {
            ["key"] = "quiz",
            ["order"] = 2,
            ["title"] = null
        });

        var ex = Assert.Throws<JsonException>(() => converter.ConvertFromProviderTyped(json.ToJsonString()));
        Assert.Contains("missing 'title'", ex.Message);
    }
}
