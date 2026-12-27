# Identity.API

Identity.API owns employee identity records, login, JWT issuance, and role/status management for the Banking Customer 360 platform.

## Endpoints

| Method | Path | Authorization | Result |
|---|---|---|---|
| POST | `/api/auth/login` | Anonymous; rate-limited | Token and employee profile |
| GET | `/api/auth/me` | Authenticated employee | Current employee profile |
| POST | `/api/auth/change-password` | Authenticated employee | `204 No Content`; revokes prior tokens |
| POST | `/api/employees` | Admin | Creates an employee |
| GET | `/api/employees` | Admin | Filtered/paged employee list |
| GET | `/api/employees/{id}` | Admin | Employee profile |
| PUT | `/api/employees/{id}` | Admin | Updates employee profile |
| PATCH | `/api/employees/{id}/role` | Admin | Changes role and revokes prior tokens |
| PATCH | `/api/employees/{id}/status` | Admin | Activates/deactivates and revokes prior tokens |
| GET | `/health` | Anonymous | API process health only; does not assert database availability |

Employee responses never include password hashes. A role/status change is serialized using a SQL Server application lock so concurrent admin changes cannot remove the last active administrator. An administrator cannot demote or deactivate their own account.

### Authorization policies

- `AdminOnly`: Admin
- `CustomerManagement`: Admin or RelationshipManager
- `ComplaintManagement`: Admin or SupportAgent
- `OperationsManagement`: Admin or OperationsOfficer

## Configuration and local setup

Prerequisites: .NET 10 SDK, SQL Server Express, and .NET EF Core tools.

The service uses `ConnectionStrings:IdentityDatabase`, and `Jwt:Issuer`, `Jwt:Audience`, `Jwt:SigningKey`, and `Jwt:ExpirationMinutes`. The development administrator uses `AdminSeed:EmployeeCode`, `AdminSeed:FullName`, `AdminSeed:Email`, and `AdminSeed:Password`. Keep signing keys and administrator passwords in User Secrets or environment variables; never add them to appsettings or source control. The signing key must contain at least 32 UTF-8 bytes, and the seed password must contain at least 12 characters.

Example setup (use your own local values; these commands do not print secrets):

```powershell
$project = "backend/Services/Identity.API/Identity.API.csproj"
dotnet user-secrets set "Jwt:SigningKey" "<local-random-key-at-least-32-bytes>" --project $project
dotnet user-secrets set "AdminSeed:Password" "<local-admin-password-at-least-12-characters>" --project $project
dotnet run --project $project --launch-profile http
```

The development seeder runs only in Development, normalizes the configured email/code, and does not replace existing employee credentials. Existing migrations are not applied automatically.

## Database migration

`AddEmployeeTokenVersion` adds a non-null integer `TokenVersion` column with default `0`; existing rows receive `0` and existing employee data is preserved.

Generate migrations from this project:

```powershell
dotnet ef migrations add <MigrationName> --project backend/Services/Identity.API/Identity.API.csproj
```

Review and back up the target database before applying. Do not run `dotnet ef database update` against an existing database without explicit approval.

After explicit approval and database review, the apply command is:

```powershell
dotnet ef database update --project backend/Services/Identity.API/Identity.API.csproj
```

## Token revocation and integration boundary

Tokens contain the employee ID, current role, and token version. Identity.API checks those claims against the employee record for each authenticated request. Password changes, role changes, and active-status changes increment the version; deactivation also blocks login. Reactivation does not restore old tokens.

Revocation is enforced by Identity.API only. Other microservices currently validate JWT signatures/claims independently and do not query the Identity database; cross-service revocation enforcement must be designed during integration.

## Verification

Run:

```powershell
dotnet build backend/Services/Identity.API/Identity.API.csproj
dotnet test backend/Tests/Identity.Tests/Identity.Tests.csproj
```

Use [Identity.API.http](./Identity.API.http) for the manual endpoint and security test sequence. The requests use environment-provided credentials and tokens; configure them locally and do not commit them.
