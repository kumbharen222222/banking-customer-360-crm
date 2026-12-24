# Complaint.API

Complaint & Grievance Management API using ASP.NET Core, EF Core, and SQLite. Complaint data and the minimal customer validation projection are stored in the service's own database; there is no cross-service customer foreign key.

## Local setup

From `backend/`, create and apply the SQLite schema:

```sh
dotnet tool install --global dotnet-ef --version 10.0.1
dotnet ef migrations add InitialComplaintSchema --project Services/Complaint.API --startup-project Services/Complaint.API --output-dir Data/Migrations
dotnet ef database update --project Services/Complaint.API --startup-project Services/Complaint.API
```

The SQLite connection defaults to `Data Source=complaint.db` in `appsettings.Development.json`. To test complaint creation locally, optionally apply `Services/Complaint.API/DevelopmentCustomerProjection.sql` to that database. This inserts one fake customer projection for development/testing only; do not apply it in production.

Configure the JWT signing key in User Secrets rather than source control. Tokens must use the configured issuer and audience and include the user's subject in `sub` and one of the SRS role names in the `role` claim:

```sh
dotnet user-secrets set "Jwt:SigningKey" "<locally-generated-random-key-of-at-least-32-bytes>" --project Services/Complaint.API
```

Without a signing key, the API starts so health checks and Swagger remain available, but all bearer tokens are rejected. No development token bypass is enabled.

Run the API from `backend/` with `dotnet run --project Services/Complaint.API --launch-profile http`. Swagger UI is at `http://localhost:5003/swagger`; use **Authorize** to provide a valid JWT. `Services/Complaint.API/Complaint.API.http` contains requests for the service and complaint workflows.

## Customer Profile integration

For now, complaint creation and customer history queries validate the active customer against the minimal local projection (`CustomerId`, `DisplayName`, `IsActive`, and `UpdatedAtUtc`). When the Customer Profile integration contract is available, replace those local lookups in `ComplaintService` with an injected Customer Profile client/adapter. Keep the same active-customer validation semantics, map its response to a small projection, and retain the complaint service's separate database boundary.

## Workflow and SLA behavior

The default priority SLAs are Critical: 4 hours, High: 24 hours, Medium: 72 hours, and Low: 120 hours. Due-soon reporting uses a configurable 24-hour window. Status changes follow Open → Assigned → InProgress → Resolved → Closed; assignment and workflow actions are captured in complaint history.

All complaint routes require a JWT with one of the SRS role labels. Customer Service Agents can see only complaints assigned to their `sub`; Complaint Supervisors, Authorized Managers, and System Administrators can see all complaints. Assignment and priority changes require a Complaint Supervisor or System Administrator. Closing a complaint also requires one of those roles.
