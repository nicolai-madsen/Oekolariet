namespace Oekolariet.Domain.Exceptions;

internal static class DomainErrorMessages
{
    public const string GameIdRequired = "Id må ikke være tomt.";
    public const string PublishedVersionRequired = "Spillet skal have en udgivet version.";
    public const string GuestNumberMustBePositive = "Gæstenummeret skal være større end nul.";
    public const string AvatarRequired = "Vælg en avatar.";
    public const string GameDurationMustBePositive = "Spillets varighed skal være større end nul.";
    public const string GameExpired = "Tiden er udløbet.";
    public const string CategoryRequired = "Vælg en kategori.";
    public const string ItemAlreadyAnswered = "Genstanden er allerede besvaret i denne runde.";
    public const string CategoryNotInGame =
    "Den valgte kategori findes ikke i denne spilrunde.";
}
