namespace Oekolariet.Application.Common.Errors;

// Someone saved a draft after it was read by the client. Maps to a 412 in the API
public sealed class ConcurrencyConflictException(Exception? inner = null) : Exception(ApplicationErrorMessages.DraftWasChangedBySomeoneElse, inner);
