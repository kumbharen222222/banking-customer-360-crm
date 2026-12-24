namespace Complaint.API.Exceptions;

public sealed class ComplaintValidationException(string message) : Exception(message)
{
}
