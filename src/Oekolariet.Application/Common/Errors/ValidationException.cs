namespace Oekolariet.Application.Common.Errors;

public sealed class ValidationException(string message) : Exception(message)
{
}
