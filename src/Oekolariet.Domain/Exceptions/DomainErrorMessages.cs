namespace Oekolariet.Domain.Exceptions;

internal static class DomainErrorMessages
{
    public const string ExhibitionNameRequired = "Navn er påkrævet.";
    public const string EmailRequired = "Email er påkrævet.";
    public const string PasswordHashRequired = "Adgangskode er påkrævet.";
    public const string IdRequired = "Id må ikke være tomt.";
    public const string PublishedVersionRequired = "Spillet skal have en udgivet version.";
    public const string GuestNumberMustBePositive = "Gæstenummeret skal være større end nul.";
    public const string AvatarRequired = "Vælg en avatar.";
    public const string CategoryRequired = "Vælg en kategori.";
    public const string GameDurationMustBePositive = "Spillets varighed skal være større end nul.";
    public const string GameExpired = "Tiden er udløbet.";
    public const string ItemAlreadyAnswered = "Genstanden er allerede besvaret i denne runde.";
    public const string CategoryNotInGame = "Den valgte kategori findes ikke i denne spilrunde.";
    public const string ExhibitionIdRequired = "ExhibitionId må ikke være tomt.";
    public const string UpdatedByRequired = "UpdatedBy er påkrævet.";
    public const string PublishedByRequired = "PublishedBy er påkrævet.";
    public const string ArchivedExhibitionCannotBePublished = "En arkiveret udstilling kan ikke udgives.";
    public const string GameHasNoItems = "Spillet har ingen genstande.";
    public const string ContentTypeRequired = "Filtypen er påkrævet.";
    public const string FileDataRequired = "Filen er tom.";
    public static string InvalidVideoId(string tileTitle) =>
    $"Video-id'et på \"{tileTitle}\" er ugyldigt. Indsæt kun id'et (11 tegn), ikke hele linket.";

    public static string ItemReferencesUnknownCategory(string itemName)
    {
        return $"'{itemName}' peger på en kategori, der ikke findes.";
    }

}
