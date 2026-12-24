namespace Customer.API.Exceptions;

public sealed class ConflictException(string message) : Exception(message);
