using System.Text.RegularExpressions;

namespace Oekolariet.Domain.Media;

// Decides whether a string is a valid YouTube video id.
// A YouTube id is exactly 11 characters: letters, digits, '-' and '_'.
public static partial class VideoIdValidator
{
    public static bool IsValid(string videoId) => VideoIdPattern().IsMatch(videoId);

    // \z = the end of the string.
    [GeneratedRegex(@"^[A-Za-z0-9_-]{11}\z")]
    private static partial Regex VideoIdPattern();
}
