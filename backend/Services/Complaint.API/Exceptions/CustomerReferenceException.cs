namespace Complaint.API.Exceptions;

public sealed class CustomerReferenceException()
    : Exception("The specified customer does not exist or is inactive.")
{
}
