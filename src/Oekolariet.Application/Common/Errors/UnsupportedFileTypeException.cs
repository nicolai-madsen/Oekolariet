namespace Oekolariet.Application.Common.Errors;

// The uploaded file is not PNG, JPEG or WebP. The API turns this into 415.
public sealed class UnsupportedFileTypeException() : Exception(ApplicationErrorMessages.FileTypeNotSupported)
{
}
