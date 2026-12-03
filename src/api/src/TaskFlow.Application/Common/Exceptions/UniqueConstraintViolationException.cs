namespace TaskFlow.Application.Common.Exceptions;

/// <summary>
/// Thrown by the persistence layer when a save breaks a unique index, so handlers can map
/// races that slip past their own uniqueness checks to a 409 without knowing the database provider.
/// </summary>
public sealed class UniqueConstraintViolationException(string message, Exception innerException)
    : Exception(message, innerException);
