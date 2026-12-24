namespace Customer.API.Exceptions;

public sealed class IdentityDependencyUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
