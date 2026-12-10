namespace Oekolariet.Domain.Content;

public sealed record Tile(
   string Key, // unique, stable: "hierarchy", "hierarchy-reduce" ...
   string? ParentKey, // null = front-page tile, otherwise the key of the owner
   int Order,
   string Title,
   string? Body,
   Guid? MediaId,
   string? VideoId = null);
