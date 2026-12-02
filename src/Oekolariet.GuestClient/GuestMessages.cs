namespace Oekolariet.GuestClient;

// Fixed UI texts for guests: one place, so every page says the same thing.
// Content (titles, Otto's texts, images) comes from the API, never from here.
// These texts must work even when the API does not answer, so they cannot come from it.
public static class GuestMessages
{
    // FURPS: errors must ask the guest to contact a staff member
    public const string LoadFailed = "Ups! Noget gik galt. Spørg en medarbejder om hjælp.";

    public const string Loading = "Henter …";

    public const string Back = "← Tilbage";
}
