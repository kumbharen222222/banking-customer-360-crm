namespace Customer.API.DTOs.Customers;

/// <summary>Customer-only aggregate counts for the global dashboard.</summary>
public sealed record CustomerDashboardSummaryResponse(
    int TotalCustomers,
    int ActiveCustomers,
    int InactiveCustomers,
    int CustomersWithActiveRelationshipManager,
    int CustomersWithoutActiveRelationshipManager);
