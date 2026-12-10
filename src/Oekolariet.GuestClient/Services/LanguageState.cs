namespace Oekolariet.GuestClient.Services;

public enum Language
{
    Danish,
    English
}

// Exclusively proof of concept. 
public class LanguageState
{
    public Language Current { get; private set; } = Language.Danish;

    public bool IsEnglish => Current == Language.English;

    public void Toggle()
    {
        Current = IsEnglish ? Language.Danish : Language.English;
    }

    public void Reset()
    {
        Current = Language.Danish;
    }
}
