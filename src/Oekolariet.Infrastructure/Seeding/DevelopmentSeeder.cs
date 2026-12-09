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

        var cardboardBin = SeedImageLoader.Load("Images/Bins/PapAffaldsspand.png", now); // Load the seed image for the cardboard bin from embedded resources and create a MediaFile object
        var plasticBin = SeedImageLoader.Load("Images/Bins/PlastAffaldsspand.png", now);
        var metalBin = SeedImageLoader.Load("Images/Bins/Metalaffaldsspand.png", now);

        db.MediaFiles.AddRange(cardboardBin, plasticBin, metalBin);

        Category[] categories =
        [
            new(Guid.NewGuid(), "Pap", MediaId: cardboardBin.Id),
            new(Guid.NewGuid(), "Plast", MediaId: plasticBin.Id),
            new(Guid.NewGuid(), "Metal", MediaId: metalBin.Id)
        ];

        var (sortingItems, sortingImages) = SortingItemSeed.Load(categories, now); // Load sorting items and their associated images from the JSON catalog
        db.MediaFiles.AddRange(sortingImages);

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

            // Otto's welcome on the material journey page
            new Tile("journey-intro", ParentKey: "journey", Order: 0, "Velkommen",
                Body: "Vælg et materiale. Så viser jeg dig, hvad der sker med det.", MediaId: null),

            // A material on the journey page
            new Tile("journey-aluminium", ParentKey: "journey", Order: 1, "Aluminium",
                Body: "Kom med! Vi følger en tom dåse hele vejen.", MediaId: null, VideoId: "IaT9WWQA3pM"),

            // The steps of the aluminium journey (Body = what Otto says)
            new Tile("journey-aluminium-1", ParentKey: "journey-aluminium", Order: 1, "Indsamling",
                Body: "Først bliver de tomme dåser samlet ind.", MediaId: null),
            new Tile("journey-aluminium-2", ParentKey: "journey-aluminium", Order: 2, "Sortering",
                Body: "Maskiner sorterer aluminium fra de andre materialer.", MediaId: null),
            new Tile("journey-aluminium-3", ParentKey: "journey-aluminium", Order: 3, "Rensning",
                Body: "Dåserne bliver renset, så metallet er rent.", MediaId: null),
            new Tile("journey-aluminium-4", ParentKey: "journey-aluminium", Order: 4, "Neddeling",
                Body: "Metallet bliver delt i små stykker.", MediaId: null),
            new Tile("journey-aluminium-5", ParentKey: "journey-aluminium", Order: 5, "Smeltning",
                Body: "Varmt, varmere, varmest! Nu smelter metallet.", MediaId: null),
            new Tile("journey-aluminium-6", ParentKey: "journey-aluminium", Order: 6, "Nyt produkt",
                Body: "Tadaa! Metallet bliver til nye ting, måske en ny dåse.", MediaId: null),
                            // Otto on the overview page
            new Tile("offer-intro", ParentKey: "offer", Order: 0, "Otto siger:",
                Body: "På RessourceCenter Vejle kan du opleve, undersøge og lære mere om affald, ressourcer, genbrug og genanvendelse.",
                MediaId: null),

            // Otto on an offer's page, if the offer has no Otto of its own ("-otto" child)
            new Tile("offer-tip", ParentKey: "offer", Order: 0, "Otto anbefaler",
                Body: "Tryk på »Tilbage«, hvis du vil se et af de andre tilbud!", MediaId: null),

            // Læringsbroen
            new Tile("offer-bridge", ParentKey: "offer", Order: 1, "Læringsbroen", Body: null, MediaId: null),
            new Tile("offer-bridge-otto", ParentKey: "offer-bridge", Order: 0, "Otto anbefaler",
                Body: "Se godt efter: Kan du følge affaldets vej?", MediaId: null),
            new Tile("offer-bridge-about", ParentKey: "offer-bridge", Order: 1, "Hvad kan du opleve?",
                Body: "Her kan besøgende få indblik i affaldets vej og lære om ressourcer, sortering og genanvendelse.\n\nHvem er det for?\nPLADSHOLDER – faktatjekkes af Økolariet/RCV",
                MediaId: null),
            new Tile("offer-bridge-fact", ParentKey: "offer-bridge", Order: 2, "Vidste du?",
                Body: "FAKTAPLADSHOLDER – indsæt godkendt fakta", MediaId: null),

            // Laboratoriet
            new Tile("offer-lab", ParentKey: "offer", Order: 2, "Laboratoriet", Body: null, MediaId: null),
            new Tile("offer-lab-otto", ParentKey: "offer-lab", Order: 0, "Otto anbefaler",
                Body: "Her må du gerne være nysgerrig og undersøge!", MediaId: null),
            new Tile("offer-lab-about", ParentKey: "offer-lab", Order: 1, "Hvad kan du opleve?",
                Body: "Et undersøgende læringsrum, hvor man kan arbejde praktisk, eksperimentere og blive klogere på materialer og ressourcer.\n\nHvem er det for?\nPLADSHOLDER – faktatjekkes af Økolariet/RCV",
                MediaId: null),
            new Tile("offer-lab-fact", ParentKey: "offer-lab", Order: 2, "Vidste du?",
                Body: "FAKTAPLADSHOLDER – indsæt godkendt fakta", MediaId: null),

            // Escaperummet
            new Tile("offer-escape", ParentKey: "offer", Order: 3, "Escaperummet", Body: null, MediaId: null),
            new Tile("offer-escape-otto", ParentKey: "offer-escape", Order: 0, "Otto anbefaler",
                Body: "PLADSHOLDER – Ottos anbefaling leveres af Økolariet/RCV.", MediaId: null),
            new Tile("offer-escape-about", ParentKey: "offer-escape", Order: 1, "Hvad kan du opleve?",
                Body: "PLADSHOLDER – beskrivelse leveres af Økolariet/RCV.\n\nHvem er det for?\nPLADSHOLDER – faktatjekkes af Økolariet/RCV",
                MediaId: null),
            new Tile("offer-escape-fact", ParentKey: "offer-escape", Order: 2, "Vidste du?",
                Body: "FAKTAPLADSHOLDER – indsæt godkendt fakta", MediaId: null),

            // Genbrugsbutikken
            new Tile("offer-shop", ParentKey: "offer", Order: 4, "Genbrugsbutikken", Body: null, MediaId: null),
            new Tile("offer-shop-otto", ParentKey: "offer-shop", Order: 0, "Otto anbefaler",
                Body: "Måske kan en andens gamle ting blive din nye favorit.", MediaId: null),
            new Tile("offer-shop-about", ParentKey: "offer-shop", Order: 1, "Hvad kan du opleve?",
                Body: "Et sted, hvor brugbare ting får mulighed for at blive brugt igen i stedet for at blive til affald.\n\nHvem er det for?\nPLADSHOLDER – faktatjekkes af Økolariet/RCV",
                MediaId: null),
            new Tile("offer-shop-fact", ParentKey: "offer-shop", Order: 2, "Vidste du?",
                Body: "FAKTAPLADSHOLDER – indsæt godkendt fakta", MediaId: null),

            // The exhibition's guide (mascot). Name and picture are content, so another exhibition can have another guide.
            new Tile("guide", ParentKey: null, Order: 0, "Otto Odder", Body: null, MediaId: null)
            ],
           
            new SortingGame(
                Title: "Sorter affaldet",
                Intro: "Træk tingene over i den rigtige spand",
                DurationSeconds: 30,
                Categories: categories,
                                Items: sortingItems));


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

