using System.Text.Json;
using System.Text.Json.Serialization;
using Oekolariet.Domain.Content;
using Oekolariet.Infrastructure.Converters;

namespace Oekolariet.Infrastructure.Tests;

public class TileJsonConverterTests
{
    // Same settings as ExhibitionContentJsonConverter, including TileJsonConverter
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(), new TileJsonConverter() },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    [Fact]
    public void Old_json_with_type_Quiz_is_read_as_key_quiz_and_keeps_title_and_mediaId()
    {
        var mediaId = Guid.NewGuid();
        var json = $$"""
            [{ "type": "Quiz", "title": "Sorteringsquizzen", "mediaId": "{{mediaId}}" }]
            """;

        var tiles = JsonSerializer.Deserialize<List<Tile>>(json, Options)!;

        var quiz = Assert.Single(tiles);
        Assert.Equal("quiz", quiz.Key);
        Assert.Equal("Sorteringsquizzen", quiz.Title);
        Assert.Equal(mediaId, quiz.MediaId);
        Assert.Null(quiz.ParentKey);
    }
    //InLineData to test multiple scenarios for the same test method.
    //Each InlineData attribute provides a different set of parameters to the test method,
    //allowing it to run multiple times with different inputs and expected outputs.
    [Theory]
    [InlineData("Hierarchy", "hierarchy", 1)]
    [InlineData("Quiz", "quiz", 2)]
    [InlineData("Journey", "journey", 3)]
    [InlineData("Offer", "offer", 4)]
    public void Every_old_type_gets_its_key_and_order(string type, string key, int order)
    {
        var json = $$"""[{ "type": "{{type}}", "title": "T" }]""";

        var tile = Assert.Single(JsonSerializer.Deserialize<List<Tile>>(json, Options)!);

        Assert.Equal(key, tile.Key);
        Assert.Equal(order, tile.Order);
    }

    [Fact]
    public void Unknown_old_type_is_rejected()
    {
        const string Json = """[{ "type": "Banana", "title": "T" }]""";

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<List<Tile>>(Json, Options));
    }

    [Fact]
    public void New_format_is_written_without_type_and_read_back_unchanged()
    {
        var tile = new Tile("hierarchy-prevent", "hierarchy", 1, "Forebyg", "Tekst", null);

        var json = JsonSerializer.Serialize(tile, Options);

        Assert.DoesNotContain("\"type\"", json);
        Assert.Equal(tile, JsonSerializer.Deserialize<Tile>(json, Options));
    }

    [Fact]
    public void VideoId_survives_a_round_trip()
    {
        var tile = new Tile("journey-aluminium", "journey", 1, "Aluminium", "Tekst", null, VideoId: "8Prg00G7MFo");

        var json = JsonSerializer.Serialize(tile, Options);
        var readBack = JsonSerializer.Deserialize<Tile>(json, Options)!;

        Assert.Equal("8Prg00G7MFo", readBack.VideoId);
    }
}
