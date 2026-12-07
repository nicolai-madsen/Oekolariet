using System.Net;
using System.Net.Http.Json;
using Oekolariet.Domain.Content;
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
    public async Task GetActiveVersion_ForSeededExhibition_ContainsOfferAreaWithOffersInOrder()
    {
        var version = await GetActiveVersionAsync(SeededExhibitionId);

        // The area is a front-page tile (no parent)
        var area = Assert.Single(version.Tiles, t => t.Key == OfferAreaKey);
        Assert.Null(area.ParentKey);

        // Otto's two texts are children of the area, but they are not offers
        Assert.Equal(OfferAreaKey, Assert.Single(version.Tiles, t => t.Key == OfferIntroKey).ParentKey);
        Assert.Equal(OfferAreaKey, Assert.Single(version.Tiles, t => t.Key == OfferTipKey).ParentKey);

        // The offers, found with the same rule as OfferSelection.razor
        var offers = OffersIn(version.Tiles);

        Assert.Equal(
            new[] { "offer-bridge", "offer-lab", "offer-escape", "offer-shop" },
            offers.Select(o => o.Key));
        Assert.Equal(new[] { 1, 2, 3, 4 }, offers.Select(o => o.Order));
    }

    // Review: "offers and info boxes have the correct ParentKey and Order" + "Otto tiles are returned correctly"
    [Fact]
    public async Task GetActiveVersion_ForSeededExhibition_EachOfferHasOwnOttoAndInfoBoxes()
    {
        var version = await GetActiveVersionAsync(SeededExhibitionId);

        foreach (var offer in OffersIn(version.Tiles))
        {
            // The offer's own Otto: the naming rule "<offer key>-otto" AND a child of the offer
            var otto = Assert.Single(version.Tiles, t => t.Key == offer.Key + OttoSuffix);
            Assert.Equal(offer.Key, otto.ParentKey);
            Assert.False(string.IsNullOrWhiteSpace(otto.Body));

            // The info boxes: the offer's other children (same rule as OfferDetail.razor)
            var boxes = version.Tiles
                .Where(t => t.ParentKey == offer.Key && t.Key != otto.Key)
                .ToList();

            Assert.NotEmpty(boxes);

            // Each box has its own place, so the order on the screen is never random
            Assert.Equal(boxes.Count, boxes.Select(b => b.Order).Distinct().Count());
        }
    }

    // The pages find tiles by Key, so two tiles with the same Key would show the wrong content
    [Fact]
    public async Task GetActiveVersion_ForSeededExhibition_HasUniqueTileKeys()
    {
        var version = await GetActiveVersionAsync(SeededExhibitionId);

        var duplicates = version.Tiles
            .GroupBy(t => t.Key)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        Assert.Empty(duplicates);
    }

    // Review: "media references are returned correctly".
    // The seed has no pictures on the offer tiles, so we publish our own version with pictures
    // on a NEW exhibition, so the seeded exhibition is not changed for the other tests.
    [Fact]
    public async Task GetActiveVersion_WithOfferTiles_ReturnsParentKeysAndMediaReferences()
    {
        // Arrange
        var exhibitionId = await fixture.CreateUnpublishedExhibitionAsync();
        var offerImage = Guid.NewGuid();
        var ottoImage = Guid.NewGuid();
        var boxImage = Guid.NewGuid();

        var content = ExhibitionContent.Empty with
        {
            Tiles =
            [
                new Tile(OfferAreaKey, ParentKey: null, Order: 1, "Tilbud", Body: null, MediaId: null),
                new Tile("offer-test", OfferAreaKey, Order: 1, "Testtilbud", Body: null, MediaId: offerImage),
                new Tile("offer-test-otto", "offer-test", Order: 0, "Otto anbefaler", "Prøv det!", MediaId: ottoImage),
                new Tile("offer-test-about", "offer-test", Order: 1, "Hvad kan du opleve?", "Noget sjovt.", MediaId: boxImage),
            ]
        };
        await fixture.PublishVersionAsync(exhibitionId, content);

        // Act
        var version = await GetActiveVersionAsync(exhibitionId);

        // Assert
        var offer = Assert.Single(version.Tiles, t => t.Key == "offer-test");
        Assert.Equal(OfferAreaKey, offer.ParentKey);
        Assert.Equal(offerImage, offer.MediaId);

        var otto = Assert.Single(version.Tiles, t => t.Key == "offer-test-otto");
        Assert.Equal("offer-test", otto.ParentKey);
        Assert.Equal("Prøv det!", otto.Body);
        Assert.Equal(ottoImage, otto.MediaId);

        var box = Assert.Single(version.Tiles, t => t.Key == "offer-test-about");
        Assert.Equal("offer-test", box.ParentKey);
        Assert.Equal(boxImage, box.MediaId);
    }

    // ─── Helpers ───

    private async Task<ActiveVersionDto> GetActiveVersionAsync(Guid exhibitionId)
    {
        var version = await fixture.Client.GetFromJsonAsync<ActiveVersionDto>(
            $"/api/v1/exhibitions/{exhibitionId}/active-version");

        Assert.NotNull(version);
        return version;
    }

    // The same rule as OfferSelection.razor: children of "offer", except Otto's two texts
    private static List<TileDto> OffersIn(IEnumerable<TileDto> tiles) =>
        tiles
            .Where(t => t.ParentKey == OfferAreaKey && t.Key != OfferIntroKey && t.Key != OfferTipKey)
            .OrderBy(t => t.Order)
            .ToList();
}
