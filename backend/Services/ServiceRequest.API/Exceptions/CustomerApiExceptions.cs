namespace ServiceRequest.API.Exceptions;

public sealed class CustomerReferenceException : Exception
{
    public CustomerReferenceException() : base("The customer was not found or is inactive.") { }
}
public sealed class CustomerApiAuthenticationException : Exception
{
    public CustomerApiAuthenticationException() : base("Customer.API authentication failed.") { }
}
public sealed class CustomerApiUnavailableException : Exception
{
    public CustomerApiUnavailableException(string message) : base(message) { }
}
public sealed class CustomerApiResponseException : Exception
{
    public CustomerApiResponseException(string message) : base(message) { }
}
