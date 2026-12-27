using System.ComponentModel.DataAnnotations;
using Customer.API.Data;
using Customer.API.DTOs.Addresses;
using Customer.API.DTOs.Common;
using Customer.API.DTOs.Customers;
using Customer.API.Exceptions;
using Customer.API.Interfaces;
using Customer.API.Models;
using Customer.API.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using CustomerEntity = global::Customer.API.Models.Customer;

namespace Customer.API.Services;

public sealed class CustomerService(CustomerDbContext context) : ICustomerService
{
    public async Task<CustomerResponse> CreateAsync(
        CreateCustomerRequest request,
        Guid actingEmployeeId,
        CancellationToken cancellationToken)
    {
        CustomerInputNormalizer.ValidateDateOfBirth(request.DateOfBirth);
        var id = Guid.NewGuid();
        var customer = new CustomerEntity
        {
            Id = id,
            CustomerNumber = $"CUS-{id:N}".ToUpperInvariant(),
            FirstName = CustomerInputNormalizer.NormalizeName(request.FirstName, "First name"),
            LastName = CustomerInputNormalizer.NormalizeName(request.LastName, "Last name"),
            Email = CustomerInputNormalizer.NormalizeEmail(request.Email),
            PhoneNumber = CustomerInputNormalizer.NormalizePhoneNumber(request.PhoneNumber),
            DateOfBirth = request.DateOfBirth!.Value,
            Status = CustomerStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedByEmployeeId = actingEmployeeId
        };

        context.Customers.Add(customer);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (IsUniqueConstraintViolation(exception))
        {
            throw new ConflictException("A customer number conflict occurred. Retry the request.");
        }

        return MapResponse(customer, [], null);
    }

    public async Task<PagedResponse<CustomerListItemResponse>> SearchAsync(
        CustomerQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var query = context.Customers.AsNoTracking().AsQueryable();

        if (parameters.Status is { } status)
        {
            if (!Enum.IsDefined(status))
            {
                throw new ValidationException("The requested customer status is invalid.");
            }

            query = query.Where(customer => customer.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var search = parameters.Search.Trim();
            var emailSearch = search.ToLowerInvariant();
            var phoneSearch = NormalizePhoneSearch(search);
            query = query.Where(customer =>
                customer.CustomerNumber.Contains(search) ||
                (customer.FirstName + " " + customer.LastName).Contains(search) ||
                customer.Email.Contains(emailSearch) ||
                (phoneSearch != null && customer.PhoneNumber.Contains(phoneSearch)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var projections = await query
            .OrderByDescending(customer => customer.CreatedAt)
            .ThenBy(customer => customer.Id)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .Select(customer => new CustomerListProjection(
                customer.Id,
                customer.CustomerNumber,
                customer.FirstName,
                customer.LastName,
                customer.Email,
                customer.PhoneNumber,
                customer.Status,
                customer.CreatedAt,
                customer.Relationships
                    .Where(relationship => relationship.IsActive)
                    .Select(relationship => (Guid?)relationship.RelationshipManagerId)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)parameters.PageSize);
        var items = projections.Select(projection => new CustomerListItemResponse(
            projection.Id,
            projection.CustomerNumber,
            projection.FirstName,
            projection.LastName,
            projection.Email,
            projection.PhoneNumber,
            projection.Status,
            CustomerInputNormalizer.AsUtcOffset(projection.CreatedAt),
            projection.CurrentRelationshipManagerId)).ToArray();

        return new PagedResponse<CustomerListItemResponse>(
            items,
            parameters.Page,
            parameters.PageSize,
            totalCount,
            totalPages,
            parameters.Page < totalPages,
            parameters.Page > 1);
    }

    public async Task<CustomerResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var projection = await GetDetailProjectionAsync(id, cancellationToken);
        return projection is null ? null : MapResponse(
            projection,
            projection.Addresses.Select(MapAddress).ToArray());
    }

    public async Task<CustomerResponse?> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        Guid actingEmployeeId,
        CancellationToken cancellationToken)
    {
        CustomerInputNormalizer.ValidateDateOfBirth(request.DateOfBirth);
        var customer = await context.Customers
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (customer is null)
        {
            return null;
        }

        customer.FirstName = CustomerInputNormalizer.NormalizeName(request.FirstName, "First name");
        customer.LastName = CustomerInputNormalizer.NormalizeName(request.LastName, "Last name");
        customer.Email = CustomerInputNormalizer.NormalizeEmail(request.Email);
        customer.PhoneNumber = CustomerInputNormalizer.NormalizePhoneNumber(request.PhoneNumber);
        customer.DateOfBirth = request.DateOfBirth!.Value;
        customer.UpdatedAt = DateTime.UtcNow;
        customer.UpdatedByEmployeeId = actingEmployeeId;

        await context.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<CustomerResponse?> UpdateStatusAsync(
        Guid id,
        CustomerStatus status,
        Guid actingEmployeeId,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ValidationException("The requested customer status is invalid.");
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.AcquireCustomerLockAsync(id, cancellationToken);
        var customer = await context.Customers
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (customer is null)
        {
            return null;
        }

        if (customer.Status != status)
        {
            customer.Status = status;
            customer.UpdatedAt = DateTime.UtcNow;
            customer.UpdatedByEmployeeId = actingEmployeeId;
            await context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<CustomerDashboardResponse?> GetDashboardAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var projection = await GetDetailProjectionAsync(id, cancellationToken);
        if (projection is null)
        {
            return null;
        }

        var assignmentSummary = await context.CustomerRelationships
            .AsNoTracking()
            .Where(relationship => relationship.CustomerId == id)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Count = group.Count(),
                CurrentAssignedAt = group
                    .Where(relationship => relationship.IsActive)
                    .Select(relationship => (DateTime?)relationship.AssignedAt)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var primaryAddress = projection.Addresses
            .Where(address => address.IsPrimary)
            .Select(MapAddress)
            .FirstOrDefault();

        return new CustomerDashboardResponse(
            projection.Id,
            projection.CustomerNumber,
            projection.FirstName,
            projection.LastName,
            projection.Email,
            projection.PhoneNumber,
            projection.Status,
            primaryAddress,
            projection.CurrentRelationshipManagerId,
            assignmentSummary?.Count ?? 0,
            assignmentSummary?.CurrentAssignedAt is { } assignedAt
                ? CustomerInputNormalizer.AsUtcOffset(assignedAt)
                : null,
            CustomerInputNormalizer.AsUtcOffset(projection.CreatedAt),
            projection.UpdatedAt is { } updatedAt
                ? CustomerInputNormalizer.AsUtcOffset(updatedAt)
                : null);
    }

    public async Task<CustomerDashboardSummaryResponse> GetDashboardSummaryAsync(
        CancellationToken cancellationToken)
    {
        var customerCounts = await context.Customers
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                Active = group.Count(customer => customer.Status == CustomerStatus.Active),
                Inactive = group.Count(customer => customer.Status == CustomerStatus.Inactive)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var total = customerCounts?.Total ?? 0;
        var withManager = await context.CustomerRelationships
            .AsNoTracking()
            .Where(relationship => relationship.IsActive)
            .Select(relationship => relationship.CustomerId)
            .Distinct()
            .CountAsync(cancellationToken);

        return new CustomerDashboardSummaryResponse(
            total,
            customerCounts?.Active ?? 0,
            customerCounts?.Inactive ?? 0,
            withManager,
            total - withManager);
    }

    private Task<CustomerDetailProjection?> GetDetailProjectionAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return context.Customers
            .AsNoTracking()
            .Where(customer => customer.Id == id)
            .Select(customer => new CustomerDetailProjection(
                customer.Id,
                customer.CustomerNumber,
                customer.FirstName,
                customer.LastName,
                customer.Email,
                customer.PhoneNumber,
                customer.DateOfBirth,
                customer.Status,
                customer.CreatedAt,
                customer.UpdatedAt,
                customer.Relationships
                    .Where(relationship => relationship.IsActive)
                    .Select(relationship => (Guid?)relationship.RelationshipManagerId)
                    .FirstOrDefault(),
                customer.Addresses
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
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static CustomerResponse MapResponse(
        CustomerDetailProjection projection,
        IReadOnlyList<CustomerAddressResponse> addresses)
    {
        return new CustomerResponse(
            projection.Id,
            projection.CustomerNumber,
            projection.FirstName,
            projection.LastName,
            projection.Email,
            projection.PhoneNumber,
            projection.DateOfBirth,
            projection.Status,
            CustomerInputNormalizer.AsUtcOffset(projection.CreatedAt),
            projection.UpdatedAt is { } updatedAt
                ? CustomerInputNormalizer.AsUtcOffset(updatedAt)
                : null,
            projection.CurrentRelationshipManagerId,
            addresses);
    }

    private static CustomerResponse MapResponse(
        CustomerEntity customer,
        IReadOnlyList<CustomerAddressResponse> addresses,
        Guid? currentRelationshipManagerId)
    {
        return new CustomerResponse(
            customer.Id,
            customer.CustomerNumber,
            customer.FirstName,
            customer.LastName,
            customer.Email,
            customer.PhoneNumber,
            customer.DateOfBirth,
            customer.Status,
            CustomerInputNormalizer.AsUtcOffset(customer.CreatedAt),
            customer.UpdatedAt is { } updatedAt
                ? CustomerInputNormalizer.AsUtcOffset(updatedAt)
                : null,
            currentRelationshipManagerId,
            addresses);
    }

    private static CustomerAddressResponse MapAddress(AddressProjection address)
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

    private static string? NormalizePhoneSearch(string search)
    {
        var digits = new string(search.Where(character => character is >= '0' and <= '9').ToArray());
        return digits.Length == 0 ? null : digits;
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException { Number: 2601 or 2627 };
    }

    private sealed record CustomerListProjection(
        Guid Id,
        string CustomerNumber,
        string FirstName,
        string LastName,
        string Email,
        string PhoneNumber,
        CustomerStatus Status,
        DateTime CreatedAt,
        Guid? CurrentRelationshipManagerId);

    private sealed record CustomerDetailProjection(
        Guid Id,
        string CustomerNumber,
        string FirstName,
        string LastName,
        string Email,
        string PhoneNumber,
        DateOnly DateOfBirth,
        CustomerStatus Status,
        DateTime CreatedAt,
        DateTime? UpdatedAt,
        Guid? CurrentRelationshipManagerId,
        List<AddressProjection> Addresses);

    private sealed record AddressProjection(
        Guid Id,
        Guid CustomerId,
        AddressType AddressType,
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
