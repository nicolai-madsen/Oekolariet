using Oekolariet.Domain.Content;

namespace Oekolariet.Domain.Tests;

public class TileValidatorTests
{
    // A small valid tree: area → offer → Otto + one info box
    private static List<Tile> CreateValidTiles() =>
    [
        new("offer", null, 1, "Tilbud", null, null),
        new("offer-bridge", "offer", 1, "Læringsbroen", null, null),
        new("offer-bridge-otto", "offer-bridge", 0, "Otto", null, null),
        new("offer-bridge-about", "offer-bridge", 1, "Hvad kan du opleve?", null, null),
    ];

    [Fact]
    public void ValidateForPublish_WithValidTree_ReturnsNoErrors()
    {
        // Arrange
        var tiles = CreateValidTiles();

        // Act
        var errors = TileValidator.ValidateForPublish(tiles);

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateForPublish_WithNoTiles_ReturnsNoErrors()
    {
        var errors = TileValidator.ValidateForPublish([]);

        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateForPublish_WithDuplicateKey_ReturnsOneError()
    {
        // Arrange
        var tiles = CreateValidTiles();
        tiles.Add(new("offer-bridge-about", "offer-bridge", 2, "Dublet", null, null));

        // Act
        var errors = TileValidator.ValidateForPublish(tiles);

        // Assert
        Assert.Single(errors);
    }

    [Fact]
    public void ValidateForPublish_WithMissingParent_ReturnsOneError()
    {
        // Arrange
        var tiles = CreateValidTiles();
        tiles.Add(new("orphan", "does-not-exist", 1, "Forældreløs", null, null));

        // Act
        var errors = TileValidator.ValidateForPublish(tiles);

        // Assert
        Assert.Single(errors);
    }

    [Fact]
    public void ValidateForPublish_WhenParentWasDeleted_ReturnsErrorForEachChild()
    {
        // Arrange: offer-bridge is gone, but its two children are still there
        var tiles = CreateValidTiles().Where(t => t.Key != "offer-bridge").ToList();

        // Act
        var errors = TileValidator.ValidateForPublish(tiles);

        // Assert
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void ValidateForPublish_WithBothProblems_ReturnsAllErrors()
    {
        // Arrange
        var tiles = CreateValidTiles();
        tiles.Add(new("offer-bridge-about", "offer-bridge", 2, "Dublet", null, null));
        tiles.Add(new("orphan", "does-not-exist", 1, "Forældreløs", null, null));

        // Act
        var errors = TileValidator.ValidateForPublish(tiles);

        // Assert: both errors at once, not only the first
        Assert.Equal(2, errors.Count);
    }
}
