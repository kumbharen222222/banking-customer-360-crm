namespace Complaint.API.Exceptions;

public sealed class ComplaintConflictException(string message) : Exception(message)
{
}
