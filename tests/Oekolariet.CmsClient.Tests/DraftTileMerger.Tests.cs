using Oekolariet.CmsClient.Services;
using Oekolariet.Shared.Exhibitions;

namespace Oekolariet.CmsClient.Tests;

public class DraftTileMergerTests
{
    // offer → bridge (Otto + one box) and lab
    private static List<TileDto> CreateTiles() =>
    [
        new("offer", null, 1, "Tilbud", null, null),
        new("offer-bridge", "offer", 1, "Læringsbroen", null, null),
        new("offer-bridge-otto", "offer-bridge", 0, "", "Hej", null),
        new("offer-bridge-about", "offer-bridge", 1, "Om", "Tekst", null),
        new("offer-lab", "offer", 2, "Laboratoriet", null, null),
    ];

    private static Dictionary<string, TileDto> Baseline(List<TileDto> tiles) =>
        tiles.ToDictionary(t => t.Key);

    private static List<TileDto> Replace(List<TileDto> tiles, TileDto changed) =>
        tiles.Select(t => t.Key == changed.Key ? changed : t).ToList();

    private static TileDto Get(List<TileDto> tiles, string key) =>
        tiles.Single(t => t.Key == key);

    [Fact]
    public void Merge_WhenOtherEditorChangedAnotherTile_KeepsBothChanges()
    {
        // Arrange: both load the same tiles. Lena renames the lab and saves, Sofia renames the bridge
        var original = CreateTiles();
        var server = Replace(original, Get(original, "offer-lab") with { Title = "Lab (Lena)" });
        var mine = Replace(original, Get(original, "offer-bridge") with { Title = "Broen (Sofia)" });

        // Act
        var merged = DraftTileMerger.Merge(server, mine, Baseline(original), new HashSet<string>());

        // Assert: both changes survive
        Assert.Equal("Broen (Sofia)", Get(merged, "offer-bridge").Title);
        Assert.Equal("Lab (Lena)", Get(merged, "offer-lab").Title);
    }

    [Fact]
    public void Merge_WhenIChangedOnlyTheTitle_KeepsServersBody()
    {
        // Arrange: another editor changed the body, I changed the title of the same tile
        var original = CreateTiles();
        var server = Replace(original, Get(original, "offer-bridge-about") with { Body = "Ny tekst" });
        var mine = Replace(original, Get(original, "offer-bridge-about") with { Title = "Ny titel" });

        // Act
        var merged = DraftTileMerger.Merge(server, mine, Baseline(original), new HashSet<string>());

        // Assert: merged field by field, so both are kept
        var about = Get(merged, "offer-bridge-about");
        Assert.Equal("Ny titel", about.Title);
        Assert.Equal("Ny tekst", about.Body);
    }

    [Fact]
    public void Merge_WithNewLocalTile_AddsIt()
    {
        // Arrange: I added a box that the server doesn't know yet
        var original = CreateTiles();
        var newBox = new TileDto("offer-bridge-new", "offer-bridge", 2, "Ny boks", null, null);
        List<TileDto> mine = [.. original, newBox];

        // Act
        var merged = DraftTileMerger.Merge(original, mine, Baseline(original), new HashSet<string>());

        // Assert
        Assert.Contains(merged, t => t.Key == "offer-bridge-new");
    }

    [Fact]
    public void Merge_WithDeletedOffer_RemovesItAndTheBoxAnotherEditorAdded()
    {
        // Arrange: I delete the bridge. At the same time another editor added a box to it
        var original = CreateTiles();
        var lenasBox = new TileDto("offer-bridge-lena", "offer-bridge", 3, "Lenas boks", null, null);
        List<TileDto> server = [.. original, lenasBox];

        var deleted = DraftTileMerger.KeyWithDescendants(original, "offer-bridge");
        var mine = original.Where(t => !deleted.Contains(t.Key)).ToList();

        // Act
        var merged = DraftTileMerger.Merge(server, mine, Baseline(original), deleted);

        // Assert: nothing from the bridge is left (not even Lena's orphaned box), the lab is kept
        Assert.DoesNotContain(merged, t => t.Key.StartsWith("offer-bridge"));
        Assert.Contains(merged, t => t.Key == "offer-lab");
    }

    [Fact]
    public void KeyWithDescendants_ReturnsTileAndAllChildren()
    {
        // Act
        var keys = DraftTileMerger.KeyWithDescendants(CreateTiles(), "offer-bridge");

        // Assert
        Assert.Equal(new[] { "offer-bridge", "offer-bridge-about", "offer-bridge-otto" }, keys.Order());
    }

    [Fact]
    public void Merge_WhenIChangedOnlyTheVideo_KeepsServersTitle()
    {
        // Arrange: another editor renamed the lab, I set its video id
        var original = CreateTiles();
        var server = Replace(original, Get(original, "offer-lab") with { Title = "Nyt navn" });
        var mine = Replace(original, Get(original, "offer-lab") with { VideoId = "abc123" });

        // Act
        var merged = DraftTileMerger.Merge(server, mine, Baseline(original), new HashSet<string>());

        // Assert: both changes are kept
        var lab = Get(merged, "offer-lab");
        Assert.Equal("Nyt navn", lab.Title);
        Assert.Equal("abc123", lab.VideoId);
    }

    [Fact]
    public void RemoveOrphans_WhenParentIsMissing_RemovesTheWholeBranch()
    {
        // Arrange: the bridge itself is gone, but its children are still there
        var tiles = CreateTiles().Where(t => t.Key != "offer-bridge").ToList();

        // Act
        var result = DraftTileMerger.RemoveOrphans(tiles);

        // Assert
        Assert.Equal(new[] { "offer", "offer-lab" }, result.Select(t => t.Key).Order());
    }
}
