using System.Text.Json;
using System.Text.Json.Serialization;
using Oekolariet.Domain.Content;

namespace Oekolariet.Infrastructure.Converters;

public sealed class TileJsonConverter : JsonConverter<Tile>
{
    // A temporary holder for a tile as it's stored in the db, which can hold both
    // the new and old format. The old format has a "type" property instead of a "key"
    private sealed record Stored(
        string? Key = null,
        string? ParentKey = null,
        int Order = 0,
        string? Title = null,
        string? Body = null,
        Guid? MediaId = null,
        string? VideoId = null,
        string? Type = null);   // only exists in the old format

    private static readonly Dictionary<string, (string Key, int Order)> Legacy = //The legacy types, before the refactor
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Hierarchy"] = ("hierarchy", 1),
            ["Quiz"] = ("quiz", 2),
            ["Journey"] = ("journey", 3),
            ["Offer"] = ("offer", 4),
        };

    public override Tile Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var stored = JsonSerializer.Deserialize<Stored>(ref reader, options)!;

        // New format: title is required
        if (stored.Key is not null)
        {
            var title = stored.Title ?? throw new JsonException("Tile is missing 'title'.");
            return new Tile(stored.Key, stored.ParentKey, stored.Order, title, stored.Body, stored.MediaId, stored.VideoId);

        }

        // Old format
        if (stored.Type is null || !Legacy.TryGetValue(stored.Type, out var old))
        {
            throw new JsonException($"Unknown tile type '{stored.Type}'.");

        }

        return new Tile(old.Key, null, old.Order, stored.Title ?? string.Empty, null, stored.MediaId);
    }

    public override void Write(Utf8JsonWriter writer, Tile tile, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(
            writer,
            new { tile.Key, tile.ParentKey, tile.Order, tile.Title, tile.Body, tile.MediaId, tile.VideoId },
            options);
}
