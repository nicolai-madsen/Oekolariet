namespace Oekolariet.Api.Endpoints;

// Formats RowVersion as an HTTP ETag
internal static class ETags
{
    public static string From(byte[] rowVersion) =>
        $"\"{Convert.ToBase64String(rowVersion)}\"";

    // Parses "AAAAAAAAB9E=" back to the 8 byte SQL server row version
    public static bool TryParse(string header, out byte[] rowVersion)
    {
        rowVersion = [];
        var value = header.Trim();
        if (value.Length < 2 || value[0] != '"' || value[^1] != '"')
        {
            return false;
        }

        var buffer = new byte[8];
        if (!Convert.TryFromBase64String(value[1..^1], buffer, out var written) || written != 8)
        {
            return false;
        }

        rowVersion = buffer;
        return true;
    }
}
