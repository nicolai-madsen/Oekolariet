namespace Oekolariet.Application.Common.Errors;

// The uploaded file is bigger than 5 MB. The API turns this into 413.
public sealed class FileTooLargeException() : Exception(ApplicationErrorMessages.FileTooLarge)
{
}
