namespace Complaint.API.Exceptions;

public sealed class CustomerApiUnavailableException(string message)
    : Exception(message)
{
}
