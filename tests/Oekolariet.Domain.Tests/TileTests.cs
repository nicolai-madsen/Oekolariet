using Oekolariet.Domain.Content;
namespace Oekolariet.Domain.Tests;

public class TileTests
{
    [Fact]
    
    public void Create_WithValidValues_ReturnsExpected()
    {
        // Arrange / Act
        var tile = new Tile("hierarchy-prevent", "hierarchy", 1, "Forebyg", "Forklaring", MediaId: null);

        // Assert
        Assert.Equal("hierarchy-prevent", tile.Key);
        Assert.Equal("hierarchy", tile.ParentKey);
        Assert.Equal(1, tile.Order);
        Assert.Equal("Forebyg", tile.Title);
        Assert.Equal("Forklaring", tile.Body);
        Assert.Null(tile.MediaId);
    }

    [Fact]
    public void Create_FrontPageTile_HasNoParent()
    {
        var tile = new Tile("hierarchy", ParentKey: null, Order: 1, "Affaldshierarkiet", Body: null, MediaId: null);

        Assert.Null(tile.ParentKey);
    }
}

