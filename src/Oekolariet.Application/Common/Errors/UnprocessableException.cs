namespace Oekolariet.Application.Common.Errors;

public sealed class UnprocessableException(IReadOnlyList<string> errors) : Exception(string.Join(" ", errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
