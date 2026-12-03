using Microsoft.EntityFrameworkCore;
using Oekolariet.Domain.Aggregates.Exhibitions;
using Oekolariet.Domain.Content;
using Oekolariet.Domain.Aggregates.Editors;
using Oekolariet.Infrastructure.Security;

namespace Oekolariet.Infrastructure.Seeding;

internal static class DevelopmentSeeder
{
    public static async Task SeedAsync(DbContext context, CancellationToken ct)
    {
        var db = (OekolarietDbContext)context;

        await SeedTestEditorAsync(db, ct);

        if (await db.Exhibitions.AnyAsync(e => e.Id == SeedIds.Exhibition, ct)) // The exhibition is already seeded (from an earlier start), so stop here
        {
            return;
        }

        var now = DateTime.UtcNow;
        var exhibition = Exhibition.Create(SeedIds.Exhibition, "Økolariet", now);

        Category[] categories =
[
            new(Guid.NewGuid(), "Pap", MediaId: null),
            new(Guid.NewGuid(), "Plast", MediaId: null),
            new(Guid.NewGuid(), "Metal", MediaId: null)
];

        var content = new ExhibitionContent(
            new Theme("#2E7D32", "#A5D6A7", "K2D", LogoMediaId: null, BackgroundMediaId: null),
            [
                new Page(
                    Guid.NewGuid(),
                    Order: 1,
                    PageLayout.TextOnly,
                    Title: "Velkommen!",
                    Body: "Hej! Jeg hedder Otto Odder. Følg med og lær om noget skrald, dude.",
                    MediaId: null),
            ],
            [
            new Tile("hierarchy", ParentKey: null, Order: 1, "Affaldshierarkiet", Body: null, MediaId: null),
            new Tile("quiz", ParentKey: null, Order: 2, "Sorteringsquizzen", Body: null, MediaId: null),
            new Tile("journey", ParentKey: null, Order: 3, "Materialernes rejse", Body: null, MediaId: null),
            new Tile("offer", ParentKey: null, Order: 4, "RessourceCenter Vejles tilbud", Body: null, MediaId: null),

            new Tile("hierarchy-prevent", ParentKey: "hierarchy", Order: 1, "Forebyggelse",
                Body: "Det bedste affald er det, der aldrig bliver lavet.", MediaId: null),
            new Tile("hierarchy-reuse", ParentKey: "hierarchy", Order: 2, "Forberedelse til genbrug",
                Body: "Tingen bliver brugt igen, måske efter en lille reparation.", MediaId: null),
            new Tile("hierarchy-recycle", ParentKey: "hierarchy", Order: 3, "Genanvendelse",
                Body: "Materialet bliver lavet om til et nyt råmateriale.", MediaId: null),
            new Tile("hierarchy-recover", ParentKey: "hierarchy", Order: 4, "Anden nyttiggørelse",
                Body: "Affaldet bliver brændt, og varmen bliver til fjernvarme og strøm.", MediaId: null),
            new Tile("hierarchy-dispose", ParentKey: "hierarchy", Order: 5, "Bortskaffelse",
                Body: "Affaldet bliver lagt på deponi. Det er den dårligste løsning.", MediaId: null),
                
            // Otto's welcome on the hierarchy page
            new Tile("hierarchy-intro", ParentKey: "hierarchy", Order: 0, "Velkommen",
                Body: "Ikke alt affald er lige godt. Tryk på et trin og find ud af hvorfor!", MediaId: null),
            // The exhibition's guide (mascot). Name and picture are content, so another exhibition can have another guide.
            new Tile("guide", ParentKey: null, Order: 0, "Otto Odder", Body: null, MediaId: null),

            // RessourceCenter Vejle's offers (front-page tile "offer")
            new Tile("offer-intro", ParentKey: "offer", Order: 0, "Velkommen",
                Body: "RessourceCenter Vejle på Voervej 12 er Vejles genbrugsplads – og meget mere. Tryk på et tilbud og se, hvad du kan opleve!", MediaId: null),
            new Tile("offer-recycling-site", ParentKey: "offer", Order: 1, "Genbrugspladsen",
                Body: "Her afleverer du dit affald sorteret i de rigtige containere. Åben hverdage 7–18 og weekend og helligdage 9–18.", MediaId: null),
            new Tile("offer-learning-bridge", ParentKey: "offer", Order: 2, "Læringsbroen",
                Body: "Gå langs ni platforme og kig direkte ned i hallerne, hvor store maskiner håndterer affaldet. Gratis i åbningstiden.", MediaId: null),
            new Tile("offer-lab", ParentKey: "offer", Order: 3, "Laboratoriet",
                Body: "Et kreativt værksted, hvor du kan reparere og upcycle gamle ting, så de får nyt liv.", MediaId: null),
            new Tile("offer-shop", ParentKey: "offer", Order: 4, "Butikken",
                Body: "Find gratis genbrugsting som porcelæn, møbler og legetøj. Åben lørdag og søndag 9–17.30.", MediaId: null),
            new Tile("offer-bygigen", ParentKey: "offer", Order: 5, "BygIgen",
                Body: "Et gratis byggemarked, hvor du kan aflevere og hente gode byggematerialer.", MediaId: null),
            ],
           
            new SortingGame(
                Title: "Sorter affaldet",
                Intro: "Træk tingene over i den rigtige spand",
                DurationSeconds: 30,
                Categories: categories,
                Items: SortingItemSeed.Load(categories)));


        // Går gennem domænet, så seed-data overholder samme regler som rigtige data.
        var version = exhibition.Publish(content, "seed@oekolariet.local", now);

        db.Exhibitions.Add(exhibition);
        db.ExhibitionVersions.Add(version);
        await db.SaveChangesAsync(ct);
    }

    public static void Seed(DbContext context)
    {
        SeedAsync(context, CancellationToken.None).GetAwaiter().GetResult();
    }

    // A test editor for development, so we can try the login. Never used in production.
    private static async Task SeedTestEditorAsync(OekolarietDbContext db, CancellationToken ct)
    {
        // Already there from an earlier start? Then do nothing.
        if (await db.Editors.AnyAsync(e => e.Id == SeedIds.Editor, ct))
        {
            return;
        }

        // The password is hashed the same way as for real editors.
        // "Udvikling123!" is a test password for development only. Real passwords are never written in code.
        var hasher = new IdentityPasswordHasher();
        var passwordHash = hasher.Hash("Udvikling123!");

        // Goes through the Domain, so the seed follows the same rules as real data
        var editor = Editor.Create(SeedIds.Editor, "admin@oekolariet.test", passwordHash, DateTime.UtcNow);

        db.Editors.Add(editor);
        await db.SaveChangesAsync(ct);
    }
}

