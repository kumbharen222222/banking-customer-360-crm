namespace Customer.API.Exceptions;

public sealed class ResourceNotFoundException(string message) : Exception(message);
