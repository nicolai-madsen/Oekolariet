namespace Oekolariet.Application.Common.Errors;

public sealed class NotFoundException(string resourceName, Guid id)
    : Exception(ApplicationErrorMessages.ResourceNotFound(resourceName, id));
