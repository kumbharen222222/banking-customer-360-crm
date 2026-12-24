namespace Complaint.API.Configuration;

public static class ComplaintRoles
{
    public const string CustomerServiceAgent = "Customer Service Agent";
    public const string ComplaintSupervisor = "Complaint Supervisor";
    public const string AuthorizedManager = "Authorized Manager";
    public const string SystemAdministrator = "System Administrator";

    public const string All =
        CustomerServiceAgent + "," +
        ComplaintSupervisor + "," +
        AuthorizedManager + "," +
        SystemAdministrator;

    public const string AgentsSupervisorsAdministrators =
        CustomerServiceAgent + "," +
        ComplaintSupervisor + "," +
        SystemAdministrator;

    public const string SupervisorsAdministrators =
        ComplaintSupervisor + "," +
        SystemAdministrator;

    public const string SupervisorsManagersAdministrators =
        ComplaintSupervisor + "," +
        AuthorizedManager + "," +
        SystemAdministrator;
}
