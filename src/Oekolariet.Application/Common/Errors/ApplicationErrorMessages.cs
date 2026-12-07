namespace Oekolariet.Application.Common.Errors;

internal static class ApplicationErrorMessages
{
    public const string LoginCredentialsRequired = "Email og adgangskode er påkrævet.";
    public const string DraftAlreadyExists = "Der findes allerede en kladde til denne udstilling.";
    public const string ExhibitionMustBePublished = "Spillet kan først startes, når udstillingen er udgivet.";
    public const string GameHasNotExpired = "Spillets tid er endnu ikke udløbet.";
    public const string FileEmpty = "Filen er tom.";
    public const string FileTooLarge = "Billedet må højst være 5 MB.";
    public const string FileTypeNotSupported = "Filen skal være PNG, JPEG eller WebP.";
    public const string FileWasChangedBySomeoneElse = "Kladdden er ændret af en anden. Hent kladden igen, og læg dine ændringer ind på ny.";

    public static string ActiveVersionMissing(Guid versionId) =>
    $"Aktiv version {versionId} mangler i databasen.";
    public static string GameVersionMissing(Guid versionId) =>
    $"Spillets udstillingsversion {versionId} mangler i databasen.";
    public static string ResourceNotFound(string resourceName, Guid id) =>
    $"{resourceName} med id {id} blev ikke fundet.";
}
