using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Oekolariet.Application.Common.Errors;
using Oekolariet.Domain.Exceptions;

namespace Oekolariet.Api.ErrorHandling;

internal sealed class ProblemDetailsExceptionHandler(
    IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Ikke fundet"),
            ConflictException => (StatusCodes.Status409Conflict, "Konflikt"),
            DomainConflictException => (StatusCodes.Status409Conflict, "Konflikt"),
            DomainException => (StatusCodes.Status400BadRequest, "Ugyldig forespørgsel"),
            UnprocessableException => (StatusCodes.Status422UnprocessableEntity, "Kladden kan ikke udgives"),

            ValidationException => (StatusCodes.Status400BadRequest, "Ugyldig forespørgsel"),
            FileTooLargeException => (StatusCodes.Status413PayloadTooLarge, "Filen er for stor"),
            UnsupportedFileTypeException => (StatusCodes.Status415UnsupportedMediaType, "Filtypen understøttes ikke"),
            ConcurrencyConflictException => (StatusCodes.Status412PreconditionFailed, "Kladden er ændret af en andden"),
            _ => (0, string.Empty),
        };

        if (status == 0)
        {
            return false;
        }

        context.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = exception.Message,
                Instance = context.Request.Path,
            },
        });
    }
}
