using Oekolariet.Shared.Exhibitions;

namespace Oekolariet.GuestClient.Services;

// Design only: how an offer looks (paper colour and torn edge).
public static class OfferPresentation
{
    //Permanent design palette
    private static readonly string[] Palette =
    [
        "#A8956A", 
        "#5F8A9E", 
        "#A86A4C", 
        "#8BAA3A", 
        "#4F7A33",
    ];

    // The seed comes from the key: the same offer always gets the same colour and edge.
    // Not GetHashCode(): string hashes in .NET change every time the app starts.
    private static int Seed(TileDto offer) => offer.Key.Sum(c => c);

    public static string ColorFor(TileDto offer) =>
        Palette[Seed(offer) % Palette.Length];

    // A torn paper edge as a CSS clip-path. Same key = same edge, so it does not flicker on re-render.
    public static string TornEdgeFor(TileDto offer)
    {
        var random = new Random(Seed(offer));
        var points = new List<string>();

        for (var x = 0; x <= 100; x += 4)
        {
            points.Add($"{x}% {random.Next(0, 11)}px");
        }

        points.Add("100% 100%");
        points.Add("0% 100%");

        return $"polygon({string.Join(", ", points)})";
    }
}
