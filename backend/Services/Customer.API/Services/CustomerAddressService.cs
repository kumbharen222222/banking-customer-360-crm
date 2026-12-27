using System.ComponentModel.DataAnnotations;
using Customer.API.Data;
using Customer.API.DTOs.Addresses;
using Customer.API.Exceptions;
using Customer.API.Interfaces;
using Customer.API.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Customer.API.Services;

public sealed class CustomerAddressService(CustomerDbContext context) : ICustomerAddressService
{
    public async Task<IReadOnlyList<CustomerAddressResponse>?> GetAllAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        if (!await context.Customers.AsNoTracking()
                .AnyAsync(customer => customer.Id == customerId, cancellationToken))
        {
            return null;
        }

        var projections = await context.CustomerAddresses
            .AsNoTracking()
            .Where(address => address.CustomerId == customerId)
            .OrderByDescending(address => address.IsPrimary)
            .ThenBy(address => address.CreatedAt)
            .Select(address => new AddressProjection(
                address.Id,
                address.CustomerId,
                address.AddressType,
                address.AddressLine1,
                address.AddressLine2,
                address.City,
                address.State,
                address.PostalCode,
                address.Country,
                address.IsPrimary,
                address.CreatedAt,
                address.UpdatedAt))
            .ToListAsync(cancellationToken);

        return projections.Select(MapResponse).ToArray();
    }

    public async Task<CustomerAddressResponse?> GetByIdAsync(
        Guid customerId,
        Guid addressId,
        CancellationToken cancellationToken)
    {
        var projection = await context.CustomerAddresses
            .AsNoTracking()
            .Where(address => address.CustomerId == customerId && address.Id == addressId)
            .Select(address => new AddressProjection(
                address.Id,
                address.CustomerId,
                address.AddressType,
                address.AddressLine1,
                address.AddressLine2,
                address.City,
                address.State,
                address.PostalCode,
                address.Country,
                address.IsPrimary,
                address.CreatedAt,
                address.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return projection is null ? null : MapResponse(projection);
    }

    public async Task<CustomerAddressResponse> CreateAsync(
        Guid customerId,
        CreateCustomerAddressRequest request,
        CancellationToken cancellationToken)
    {
        ValidateRequest(request.AddressType, request.AddressLine1, request.City, request.State, request.PostalCode, request.Country);
        await using var transaction = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        await context.AcquireCustomerLockAsync(customerId, cancellationToken);
        if (!await context.Customers.AnyAsync(customer => customer.Id == customerId, cancellationToken))
        {
            throw new ResourceNotFoundException("Customer not found.");
        }

        var hasPrimaryAddress = await context.CustomerAddresses
            .AnyAsync(address => address.CustomerId == customerId && address.IsPrimary, cancellationToken);
        var makePrimary = request.IsPrimary || !hasPrimaryAddress;
        if (makePrimary)
        {
            await ClearOtherPrimaryAddressesAsync(customerId, null, DateTime.UtcNow, cancellationToken);
        }

        var address = new CustomerAddress
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            AddressType = request.AddressType!.Value,
            AddressLine1 = Normalize(request.AddressLine1),
            AddressLine2 = NormalizeOptional(request.AddressLine2),
            City = Normalize(request.City),
            State = Normalize(request.State),
            PostalCode = Normalize(request.PostalCode),
            Country = Normalize(request.Country),
            IsPrimary = makePrimary,
            CreatedAt = DateTime.UtcNow
        };
        context.CustomerAddresses.Add(address);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new ConflictException("Only one primary address is allowed for a customer.");
        }

        await transaction.CommitAsync(cancellationToken);
        return MapResponse(address);
    }

    public async Task<CustomerAddressResponse?> UpdateAsync(
        Guid customerId,
        Guid addressId,
        UpdateCustomerAddressRequest request,
        CancellationToken cancellationToken)
    {
        ValidateRequest(request.AddressType, request.AddressLine1, request.City, request.State, request.PostalCode, request.Country);
        await using var transaction = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        await context.AcquireCustomerLockAsync(customerId, cancellationToken);
        var address = await context.CustomerAddresses
            .FirstOrDefaultAsync(
                item => item.CustomerId == customerId && item.Id == addressId,
                cancellationToken);
        if (address is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        if (request.IsPrimary)
        {
            await ClearOtherPrimaryAddressesAsync(customerId, addressId, now, cancellationToken);
        }

        address.AddressType = request.AddressType!.Value;
        address.AddressLine1 = Normalize(request.AddressLine1);
        address.AddressLine2 = NormalizeOptional(request.AddressLine2);
        address.City = Normalize(request.City);
        address.State = Normalize(request.State);
        address.PostalCode = Normalize(request.PostalCode);
        address.Country = Normalize(request.Country);
        address.IsPrimary = request.IsPrimary;
        address.UpdatedAt = now;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            throw new ConflictException("Only one primary address is allowed for a customer.");
        }

        await transaction.CommitAsync(cancellationToken);
        return MapResponse(address);
    }

    public async Task<bool> DeleteAsync(
        Guid customerId,
        Guid addressId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.AcquireCustomerLockAsync(customerId, cancellationToken);
        var address = await context.CustomerAddresses
            .FirstOrDefaultAsync(
                item => item.CustomerId == customerId && item.Id == addressId,
                cancellationToken);
        if (address is null)
        {
            return false;
        }

        context.CustomerAddresses.Remove(address);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<CustomerAddressResponse?> SetPrimaryAsync(
        Guid customerId,
        Guid addressId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        await context.AcquireCustomerLockAsync(customerId, cancellationToken);
        var address = await context.CustomerAddresses
            .FirstOrDefaultAsync(
                item => item.CustomerId == customerId && item.Id == addressId,
                cancellationToken);
        if (address is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        if (!address.IsPrimary)
        {
            await ClearOtherPrimaryAddressesAsync(customerId, addressId, now, cancellationToken);
            address.IsPrimary = true;
            address.UpdatedAt = now;
            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                throw new ConflictException("Only one primary address is allowed for a customer.");
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return MapResponse(address);
    }

    private Task<int> ClearOtherPrimaryAddressesAsync(
        Guid customerId,
        Guid? exceptAddressId,
        DateTime updatedAt,
        CancellationToken cancellationToken)
    {
        return context.CustomerAddresses
            .Where(address =>
                address.CustomerId == customerId &&
                address.IsPrimary &&
                (exceptAddressId == null || address.Id != exceptAddressId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(address => address.IsPrimary, false)
                .SetProperty(address => address.UpdatedAt, updatedAt), cancellationToken);
    }

    private static void ValidateRequest(
        Models.Enums.AddressType? addressType,
        string addressLine1,
        string city,
        string state,
        string postalCode,
        string country)
    {
        if (addressType is null || !Enum.IsDefined(addressType.Value))
        {
            throw new ValidationException("A valid address type is required.");
        }

        _ = Normalize(addressLine1);
        _ = Normalize(city);
        _ = Normalize(state);
        _ = Normalize(postalCode);
        _ = Normalize(country);
    }

    private static string Normalize(string value)
    {
        var normalized = value.Trim();
        if (normalized.Length == 0)
        {
            throw new ValidationException("Required address fields cannot be empty.");
        }

        return normalized;
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static CustomerAddressResponse MapResponse(CustomerAddress address)
    {
        return new CustomerAddressResponse(
            address.Id,
            address.CustomerId,
            address.AddressType,
            address.AddressLine1,
            address.AddressLine2,
            address.City,
            address.State,
            address.PostalCode,
            address.Country,
            address.IsPrimary,
            CustomerInputNormalizer.AsUtcOffset(address.CreatedAt),
            address.UpdatedAt is { } updatedAt
                ? CustomerInputNormalizer.AsUtcOffset(updatedAt)
                : null);
    }

    private static CustomerAddressResponse MapResponse(AddressProjection address)
    {
        return new CustomerAddressResponse(
            address.Id,
            address.CustomerId,
            address.AddressType,
            address.AddressLine1,
            address.AddressLine2,
            address.City,
            address.State,
            address.PostalCode,
            address.Country,
            address.IsPrimary,
            CustomerInputNormalizer.AsUtcOffset(address.CreatedAt),
            address.UpdatedAt is { } updatedAt
                ? CustomerInputNormalizer.AsUtcOffset(updatedAt)
                : null);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException { Number: 2601 or 2627 };
    }

    private sealed record AddressProjection(
        Guid Id,
        Guid CustomerId,
        Models.Enums.AddressType AddressType,
        string AddressLine1,
        string? AddressLine2,
        string City,
        string State,
        string PostalCode,
        string Country,
        bool IsPrimary,
        DateTime CreatedAt,
        DateTime? UpdatedAt);
}
