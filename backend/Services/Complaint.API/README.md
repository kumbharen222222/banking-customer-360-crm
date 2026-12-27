# Complaint.API

Complaint and grievance management API using ASP.NET Core, EF Core, and SQL Server. Complaint data is stored in this service's database. `CustomerId` is a logical GUID reference owned by Customer.API; Complaint.API does not create or maintain customer records.

## Local setup

From `backend/`, configure the Complaint.API SQL Server connection string and JWT signing key using User Secrets or environment variables. Do not commit secrets:

```powershell
dotnet user-secrets set "Jwt:SigningKey" "<local-random-key-at-least-32-bytes>" --project .\Services\Complaint.API
$env:CustomerApi__BaseUrl = "http://localhost:5001"
```

Development configuration defaults Customer.API to `http://localhost:5001`. Outside development, set `CustomerApi__BaseUrl` to the trusted Customer.API HTTPS origin. The URL must be an origin without a path, credentials, query, or fragment. The HTTP client has a five-second timeout and does not follow redirects.

Run Complaint.API from `backend/`:

```powershell
dotnet run --project .\Services\Complaint.API --launch-profile http
```

Complaint.API listens on port 5003; Customer.API listens on port 5001. Swagger UI is available at `http://localhost:5003/swagger` in development. [`Complaint.API.http`](./Complaint.API.http) contains protected route examples.

## Customer validation and authorization

Complaint creation and customer-specific complaint queries call `GET /api/customers/{customerId}`. Complaint.API forwards the incoming Bearer token only to the configured Customer.API origin. The response is checked for a matching ID and `Active` status. A compact projection is used; the first and last names are retained only as the existing complaint detail response's customer display-name snapshot.

Customer lookup failures are distinct:

- Customer missing or inactive: `404 Not Found`.
- Customer.API rejects forwarded authentication: `502 Bad Gateway`.
- Malformed or mismatched response: `502 Bad Gateway`.
- Customer.API outage or timeout: `503 Service Unavailable`.

No customer data is queried from Complaint.API's database. Historical complaint display names are stored as snapshots so complaint reads do not depend on a live Customer.API request.

All complaint routes require a JWT with an allowed role. Customer Service Agents can see only complaints assigned to their `sub`; Complaint Supervisors, Authorized Managers, and System Administrators can see all complaints. Assignment and priority changes require a Complaint Supervisor or System Administrator. Closing a complaint also requires one of those roles.

## Database migrations

Complaint.API uses `ConnectionStrings:ComplaintDatabase` with SQL Server. List migrations and generate a reviewable SQL script from `backend/`:

```powershell
dotnet ef migrations list --project .\Services\Complaint.API --startup-project .\Services\Complaint.API
dotnet ef migrations script --project .\Services\Complaint.API --startup-project .\Services\Complaint.API --output .\complaint-migrations.sql
```

`RemoveLocalCustomerMirror` adds a nullable customer display-name snapshot, backfills it from the former local `Customers` table, then removes that table. The migration does not add a foreign key from complaints to Customer.API. Review the current database schema and `__EFMigrationsHistory` before applying it: the migration has not been applied, and applying it requires explicit approval.

## SLA and tests

Default priority SLAs are Critical: 4 hours, High: 24 hours, Medium: 72 hours, and Low: 120 hours. Due-soon reporting uses a configurable 24-hour window. Status changes follow Open → Assigned → InProgress → Resolved → Closed; assignment and workflow actions are captured in complaint history.

Run Complaint.API unit tests from the repository root:

```powershell
dotnet test .\backend\Tests\Complaint.Tests\Complaint.Tests.csproj
```

The customer client tests cover active, inactive, and missing customers; forwarded authentication; downstream authentication failures; malformed responses; dependency errors/timeouts; and HTTP error mapping.
