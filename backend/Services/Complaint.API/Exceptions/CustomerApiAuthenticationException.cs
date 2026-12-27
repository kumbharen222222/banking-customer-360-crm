namespace Complaint.API.Exceptions;

public sealed class CustomerApiAuthenticationException()
    : Exception("Customer.API rejected the forwarded authentication.")
{
}
