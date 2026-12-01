using System.Text.Json.Nodes;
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
}
