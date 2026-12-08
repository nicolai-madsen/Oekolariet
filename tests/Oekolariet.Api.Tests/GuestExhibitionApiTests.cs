using System.Net;
using System.Net.Http.Json;
using Oekolariet.Domain.Content;
using Oekolariet.Infrastructure.Seeding;
using Oekolariet.Shared.Exhibitions;

namespace Oekolariet.Api.Tests;

// Run with Docker running. These tests call the guest endpoint anonymously
// and verify that guests can retrieve only published exhibition versions.
[Collection("ApiTests")]
public sealed class GuestExhibitionApiTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task GetActiveVersion_ForPublishedExhibition_ReturnsItsVersion()
    {
        // The development seed creates this exhibition with an active version.
        var exhibitionId = Guid.Parse("9b1d5e2a-0c4f-4e7a-9a51-3f1c0e8b0001");
        var path = $"/api/v1/exhibitions/{exhibitionId}/active-version";

        using var response = await fixture.Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var version = await response.Content.ReadFromJsonAsync<ActiveVersionDto>();
        Assert.NotNull(version);
        Assert.Equal(exhibitionId, version.ExhibitionId);
        Assert.NotEqual(Guid.Empty, version.VersionId);
    }

    [Fact]
    public async Task GetActiveVersion_ForUnknownExhibition_ReturnsNotFound()
    {
        var path = $"/api/v1/exhibitions/{Guid.NewGuid()}/active-version";

        using var response = await fixture.Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetActiveVersion_ForUnpublishedExhibition_ReturnsNotFound()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var path = $"/api/v1/exhibitions/{exhibitionId}/active-version";

        using var response = await fixture.Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }


    [Fact]
    public async Task GetActiveVersion_ForSeededExhibition_ReturnsMaterialJourneyTiles()
    {
        // Arrange
        var exhibitionId = Guid.Parse("9b1d5e2a-0c4f-4e7a-9a51-3f1c0e8b0001");
        var path = $"/api/v1/exhibitions/{exhibitionId}/active-version";

        // Act
        var version = await fixture.Client.GetFromJsonAsync<ActiveVersionDto>(path);

        // Assert: Otto's welcome and the aluminium material belong to the "journey" area
        Assert.NotNull(version);
        var intro = Assert.Single(version.Tiles, t => t.Key == "journey-intro");
        var aluminium = Assert.Single(version.Tiles, t => t.Key == "journey-aluminium");
        Assert.Equal("journey", intro.ParentKey);
        Assert.Equal("journey", aluminium.ParentKey);
    }

    [Fact]
    public async Task GetActiveVersion_ForSeededExhibition_ReturnsAluminiumStepsInOrder()
    {
        // Arrange
        var exhibitionId = Guid.Parse("9b1d5e2a-0c4f-4e7a-9a51-3f1c0e8b0001");
        var path = $"/api/v1/exhibitions/{exhibitionId}/active-version";

        // Act
        var version = await fixture.Client.GetFromJsonAsync<ActiveVersionDto>(path);

        // Assert: the six steps are children of "journey-aluminium" and are numbered 1 to 6
        Assert.NotNull(version);
        var steps = version.Tiles
            .Where(t => t.ParentKey == "journey-aluminium")
            .OrderBy(t => t.Order)
            .ToList();

        Assert.Equal(6, steps.Count);
        Assert.Equal([1, 2, 3, 4, 5, 6], steps.Select(s => s.Order));
        Assert.Equal("Indsamling", steps[0].Title);
        Assert.Equal("Nyt produkt", steps[5].Title);
    }

    [Theory]
    [InlineData("guide")]
    [InlineData("offer")]
    [InlineData("offer-intro")]
    [InlineData("offer-tip")]
    public async Task GetActiveVersion_ForSeededExhibition_ContainsAnchorThePagesNeed(string anchorKey)
    {
        var version = await GetActiveVersionAsync(SeedIds.Exhibition);

        Assert.Single(version.Tiles, t => t.Key == anchorKey);
    }

    [Fact]
    public async Task GetActiveVersion_ForSeededExhibition_HasUniqueTileKeys()
    {
        var version = await GetActiveVersionAsync(SeedIds.Exhibition);

        var duplicates = version.Tiles
            .GroupBy(t => t.Key)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        Assert.Empty(duplicates);
    }

    [Fact] //Will fail if the order of the offers changes in the seed data, change this test if needed 
    public async Task GetActiveVersion_ForSeededExhibition_HasTheOffersUnderOfferInOrder()
    {
        var version = await GetActiveVersionAsync(SeedIds.Exhibition);

        var offers = version.Tiles
            .Where(t => t.ParentKey == "offer" && t.Key is not "offer-intro" and not "offer-tip")
            .OrderBy(t => t.Order)
            .Select(t => t.Key);

        string[] expected = ["offer-bridge", "offer-lab", "offer-escape", "offer-shop"];
        Assert.Equal(expected, offers);
    }

    [Fact]
    public async Task GetActiveVersion_ForSeededExhibition_EveryParentKeyPointsToAnExistingTile()
    {
        var version = await GetActiveVersionAsync(SeedIds.Exhibition);
        var keys = version.Tiles.Select(t => t.Key).ToHashSet();

        var orphans = version.Tiles
            .Where(t => t.ParentKey is not null && !keys.Contains(t.ParentKey))
            .Select(t => $"{t.Key} -> {t.ParentKey}");

        Assert.Empty(orphans);
    }

    [Fact]
    public async Task GetActiveVersion_ForSeededExhibition_EveryTileHangsUnderAFrontPageTile()
    {
        var version = await GetActiveVersionAsync(SeedIds.Exhibition);
        var byKey = version.Tiles.ToDictionary(t => t.Key);

        foreach (var tile in version.Tiles)
        {
            var current = tile;
            var steps = 0;

            while (current.ParentKey is not null)
            {
                Assert.True(byKey.TryGetValue(current.ParentKey, out var parent), $"{current.Key} has no parent");
                current = parent;

                steps++;
                Assert.True(steps <= byKey.Count, $"{tile.Key} is part of a loop");
            }
        }
    }


    [Fact]
    public async Task GetActiveVersion_WithNewTiles_ReturnsThemUnchanged()
    {
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();

        var parent = new Tile(NewKey(), ParentKey: null, Order: 1, NewText(), Body: null, MediaId: null);
        var child = new Tile(NewKey(), parent.Key, Order: 2, NewText(), NewText(), MediaId: Guid.NewGuid());
        var grandchild = new Tile(NewKey(), child.Key, Order: 3, NewText(), NewText(), MediaId: Guid.NewGuid());
        Tile[] expected = [parent, child, grandchild];

        await fixture.PublishVersionAsync(exhibitionId, ExhibitionContent.Empty with { Tiles = expected });

        var version = await GetActiveVersionAsync(exhibitionId);

        foreach (var tile in expected)
        {
            var returned = Assert.Single(version.Tiles, t => t.Key == tile.Key);
            Assert.Equal(tile.ParentKey, returned.ParentKey);
            Assert.Equal(tile.Order, returned.Order);
            Assert.Equal(tile.Title, returned.Title);
            Assert.Equal(tile.Body, returned.Body);
            Assert.Equal(tile.MediaId, returned.MediaId);
        }
    }

    //Helper

    private async Task<ActiveVersionDto> GetActiveVersionAsync(Guid exhibitionId)
    {
        var version = await fixture.Client.GetFromJsonAsync<ActiveVersionDto>(
            $"/api/v1/exhibitions/{exhibitionId}/active-version");

        Assert.NotNull(version);
        return version;
    }

    private static string NewKey() => Guid.NewGuid().ToString("N");
    private static string NewText() => Guid.NewGuid().ToString("N");
}
