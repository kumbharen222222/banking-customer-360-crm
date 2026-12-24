namespace Complaint.API.Interfaces;

public interface ICustomerApiClient
{
    Task<CustomerReference> GetActiveCustomerAsync(
        Guid customerId,
        string authorizationHeader,
        CancellationToken cancellationToken);
}

public sealed record CustomerReference(Guid Id, string? DisplayName);
