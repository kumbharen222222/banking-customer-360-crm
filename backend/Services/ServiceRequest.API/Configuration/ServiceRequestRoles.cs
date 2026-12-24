namespace ServiceRequest.API.Configuration;

public static class ServiceRequestRoles
{
    public const string Admin = "Admin";
    public const string RelationshipManager = "RelationshipManager";
    public const string SupportAgent = "SupportAgent";
    public const string OperationsOfficer = "OperationsOfficer";

    public const string AllEmployeesPolicy = "AllEmployees";
    public const string OperationsOrAdminPolicy = "OperationsOrAdmin";

    public static readonly string[] All =
    [
        Admin,
        RelationshipManager,
        SupportAgent,
        OperationsOfficer
    ];

    public static readonly string[] OperationsOrAdmin =
    [
        Admin,
        OperationsOfficer
    ];
}
