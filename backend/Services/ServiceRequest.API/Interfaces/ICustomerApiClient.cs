namespace ServiceRequest.API.Interfaces;

public interface ICustomerApiClient
{
    Task VerifyActiveCustomerAsync(Guid customerId, string authorizationHeader, CancellationToken cancellationToken);
}
