namespace Customer.API.Interfaces;

public interface IRelationshipManagerValidator
{
    Task ValidateAsync(
        Guid employeeId,
        string bearerToken,
        CancellationToken cancellationToken);
}
