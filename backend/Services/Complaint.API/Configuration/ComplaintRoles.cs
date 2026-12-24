namespace Complaint.API.Configuration;

public static class ComplaintRoles
{
    public const string SupportAgent = "SupportAgent";
    public const string OperationsOfficer = "OperationsOfficer";
    public const string RelationshipManager = "RelationshipManager";
    public const string Admin = "Admin";

    public const string All =
        SupportAgent + "," +
        OperationsOfficer + "," +
        RelationshipManager + "," +
        Admin;

    public const string AgentsSupervisorsAdministrators =
        SupportAgent + "," +
        OperationsOfficer + "," +
        Admin;

    public const string SupervisorsAdministrators =
        OperationsOfficer + "," +
        Admin;

    public const string SupervisorsManagersAdministrators =
        OperationsOfficer + "," +
        RelationshipManager + "," +
        Admin;
}
