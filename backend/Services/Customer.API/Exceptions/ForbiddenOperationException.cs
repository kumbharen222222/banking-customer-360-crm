namespace Customer.API.Exceptions;

public sealed class ForbiddenOperationException(string message) : Exception(message);
