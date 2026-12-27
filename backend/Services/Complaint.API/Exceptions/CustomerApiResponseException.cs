namespace Complaint.API.Exceptions;

public sealed class CustomerApiResponseException(string message)
    : Exception(message)
{
}
