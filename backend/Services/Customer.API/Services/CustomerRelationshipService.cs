using Customer.API.Data;
using Customer.API.DTOs.Relationships;
using Customer.API.Exceptions;
using Customer.API.Interfaces;
using Customer.API.Models;
using Customer.API.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Customer.API.Services;

public sealed class CustomerRelationshipService(
    CustomerDbContext context,
    IRelationshipManagerValidator relationshipManagerValidator) : ICustomerRelationshipService
{
    public async Task<RelationshipAssignmentResult> AssignAsync(
        Guid customerId,
        Guid relationshipManagerId,
        Guid assignedByEmployeeId,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        var customerStatus = await context.Customers
            .AsNoTracking()
            .Where(customer => customer.Id == customerId)
            .Select(customer => (CustomerStatus?)customer.Status)
            .FirstOrDefaultAsync(cancellationToken);
        if (customerStatus is null)
        {
            throw new ResourceNotFoundException("Customer not found.");
        }

        if (customerStatus != CustomerStatus.Active)
        {
            throw new ConflictException("A relationship manager cannot be assigned to an inactive customer.");
        }

        if (relationshipManagerId == Guid.Empty)
        {
            throw new System.ComponentModel.DataAnnotations.ValidationException(
                "A relationship manager identifier is required.");
        }

        await relationshipManagerValidator.ValidateAsync(
            relationshipManagerId,
            bearerToken,
            cancellationToken);

        await using var transaction = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        await context.AcquireCustomerLockAsync(customerId, cancellationToken);

        var customer = await context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == customerId, cancellationToken);
        if (customer is null)
        {
            throw new ResourceNotFoundException("Customer not found.");
        }

        if (customer.Status != CustomerStatus.Active)
        {
            throw new ConflictException("A relationship manager cannot be assigned to an inactive customer.");
        }

        var current = await context.CustomerRelationships
            .AsNoTracking()
            .FirstOrDefaultAsync(
                relationship => relationship.CustomerId == customerId && relationship.IsActive,
                cancellationToken);
        if (current?.RelationshipManagerId == relationshipManagerId)
        {
            await transaction.CommitAsync(cancellationToken);
            return new RelationshipAssignmentResult(MapResponse(current), false);
        }

        var now = DateTime.UtcNow;
        if (current is not null)
        {
            await context.CustomerRelationships
                .Where(relationship => relationship.Id == current.Id && relationship.IsActive)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(relationship => relationship.IsActive, false)
                    .SetProperty(relationship => relationship.EndedAt, now), cancellationToken);
        }

        var assignment = new CustomerRelationship
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            RelationshipManagerId = relationshipManagerId,
            AssignedByEmployeeId = assignedByEmployeeId,
            AssignedAt = now,
            IsActive = true
        };
        context.CustomerRelationships.Add(assignment);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new ConflictException("The customer's relationship manager changed concurrently. Retry the request.");
        }

        await transaction.CommitAsync(cancellationToken);
        return new RelationshipAssignmentResult(MapResponse(assignment), true);
    }

    public async Task<IReadOnlyList<CustomerRelationshipResponse>?> GetHistoryAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        if (!await context.Customers.AsNoTracking()
                .AnyAsync(customer => customer.Id == customerId, cancellationToken))
        {
            return null;
        }

        var history = await context.CustomerRelationships
            .AsNoTracking()
            .Where(relationship => relationship.CustomerId == customerId)
            .OrderByDescending(relationship => relationship.AssignedAt)
            .ThenBy(relationship => relationship.Id)
            .Select(relationship => new RelationshipProjection(
                relationship.Id,
                relationship.CustomerId,
                relationship.RelationshipManagerId,
                relationship.AssignedByEmployeeId,
                relationship.AssignedAt,
                relationship.EndedAt,
                relationship.IsActive))
            .ToListAsync(cancellationToken);

        return history.Select(MapResponse).ToArray();
    }

    public async Task<bool> EndCurrentAsync(Guid customerId, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.AcquireCustomerLockAsync(customerId, cancellationToken);
        if (!await context.Customers.AsNoTracking()
                .AnyAsync(customer => customer.Id == customerId, cancellationToken))
        {
            throw new ResourceNotFoundException("Customer not found.");
        }

        var now = DateTime.UtcNow;
        var updated = await context.CustomerRelationships
            .Where(relationship => relationship.CustomerId == customerId && relationship.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(relationship => relationship.IsActive, false)
                .SetProperty(relationship => relationship.EndedAt, now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return updated > 0;
    }

    private static CustomerRelationshipResponse MapResponse(CustomerRelationship relationship)
    {
        return new CustomerRelationshipResponse(
            relationship.Id,
            relationship.CustomerId,
            relationship.RelationshipManagerId,
            relationship.AssignedByEmployeeId,
            CustomerInputNormalizer.AsUtcOffset(relationship.AssignedAt),
            relationship.EndedAt is { } endedAt
                ? CustomerInputNormalizer.AsUtcOffset(endedAt)
                : null,
            relationship.IsActive);
    }

    private static CustomerRelationshipResponse MapResponse(RelationshipProjection relationship)
    {
        return new CustomerRelationshipResponse(
            relationship.Id,
            relationship.CustomerId,
            relationship.RelationshipManagerId,
            relationship.AssignedByEmployeeId,
            CustomerInputNormalizer.AsUtcOffset(relationship.AssignedAt),
            relationship.EndedAt is { } endedAt
                ? CustomerInputNormalizer.AsUtcOffset(endedAt)
                : null,
            relationship.IsActive);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException { Number: 2601 or 2627 };
    }

    private sealed record RelationshipProjection(
        Guid Id,
        Guid CustomerId,
        Guid RelationshipManagerId,
        Guid AssignedByEmployeeId,
        DateTime AssignedAt,
        DateTime? EndedAt,
        bool IsActive);
}
