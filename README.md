# Banking Customer 360 & Relationship Management Platform (Banking360)

[![Angular](https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white)](https://angular.dev/)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.9-3178C6?logo=typescript&logoColor=white)](https://www.typescriptlang.org/)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![SQL Server](https://img.shields.io/badge/SQL_Server-Express-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![YARP](https://img.shields.io/badge/API_Gateway-YARP-5C2D91)](https://microsoft.github.io/reverse-proxy/)

Banking360 is an internal banking CRM application built for the HCL Full Stack .NET Hackathon. It gives authorized bank employees a unified view of customer relationships and service workflows through an Angular portal, a YARP API gateway, and five ASP.NET Core services.

> **Scope:** Banking360 is an internal customer relationship management application. It is not a replacement for a core banking system and does not process real financial transactions.

## Business problem

Customer details and service work can be spread across separate teams and systems. Employees may lack a convenient, shared view of a customer's relationship, accounts, transaction history, complaints, service requests, and previous communications. That fragmentation makes it harder to understand customer context and coordinate follow-up.

## Proposed solution and business objectives

Banking360 provides service-owned APIs and a Customer 360 profile that bring relevant CRM information together for authorized employees. Its objectives are to:

- Make customer profiles, relationship-manager assignments, and service history easier to find.
- Support role-aware customer, complaint, account, service-request, and employee workflows.
- Keep each service's data and schema under that service's ownership.
- Demonstrate a maintainable full-stack architecture using Angular, ASP.NET Core, EF Core, SQL Server, JWT, and YARP.

## Key features

- Customer profiles, search, addresses, status, and relationship-manager assignment history.
- Customer account visibility, account summaries, and recorded transaction history; no real banking transactions are executed.
- Complaint intake, assignment, priority and status changes, notes, resolution history, and supervisory dashboard data.
- Service-request intake, assignment, approval/rejection, and request history.
- Communication-history records associated with customers and service requests. These are records only; the application does not send email, SMS, or WhatsApp messages.
- Employee login, current-employee profile, password change, and administrator-controlled employee management.
- JWT authentication and backend role authorization.
- A Customer 360 profile view that requests data from multiple services and can report partial section failures.

Backend API workflows are more complete than the Angular screen set. See [Known limitations](#known-limitations-and-future-enhancements).

## Technology stack

| Area | Technologies |
|---|---|
| Frontend | Angular 21, TypeScript, RxJS, SCSS |
| Backend | ASP.NET Core Web API, C#, .NET 10 |
| Data access | Entity Framework Core, SQL Server Express |
| Gateway and security | YARP, JWT Bearer authentication, role-based authorization |
| Quality and collaboration | xUnit, Vitest, Git, GitHub |

## System architecture

```mermaid
flowchart LR
    Browser["Employee browser<br/>Angular :4200"] -->|" /api/*, JWT "| Gateway["YARP API Gateway :5000"]

    Gateway --> Identity["Identity.API :5005"]
    Gateway --> Customer["Customer.API :5001"]
    Gateway --> Account["Account.API :5002"]
    Gateway --> Complaint["Complaint.API :5003"]
    Gateway --> Requests["ServiceRequest.API :5004"]

    Account -. "validate active customer over HTTP" .-> Customer
    Complaint -. "validate active customer over HTTP" .-> Customer
    Requests -. "validate active customer over HTTP" .-> Customer
    Customer -. "validate relationship manager over HTTP" .-> Identity

    Identity --> IdentityDb[("Identity database")]
    Customer --> CustomerDb[("Customer database")]
    Account --> AccountDb[("Account database")]
    Complaint --> ComplaintDb[("Complaint database")]
    Requests --> RequestDb[("Service-request database")]
```

In the local development setup, the browser sends API traffic through the gateway at port `5000`. Each API owns its database and validates incoming bearer tokens; the gateway also protects proxied business routes. The inter-service calls shown above are synchronous HTTP calls, not database joins or event-bus messages.

## Microservice responsibilities

| Service | Port | Responsibility | Owned data |
|---|---:|---|---|
| `Identity.API` | 5005 | Employee authentication, JWT issuance, current-employee/password endpoints, and administrator employee management | Employees and authentication state |
| `Customer.API` | 5001 | Customer search/profile/status, addresses, dashboard summaries, and relationship-manager history | Customers, addresses, and relationships |
| `Account.API` | 5002 | Accounts, customer account summaries, and transaction-history records | Accounts and transactions |
| `Complaint.API` | 5003 | Complaint intake, work queue, assignments, priority/status, notes, resolution, categories, and dashboard | Complaints and complaint history |
| `ServiceRequest.API` | 5004 | Service requests, assignments, approvals, approval/status history, and communication records | Requests, approvals, histories, and communications |
| `Banking.ApiGateway` | 5000 | JWT-protected YARP routing, CORS, correlation IDs, and gateway health | No business database |

## Customer 360 unified dashboard

The Angular route `/customers/:id/overview` is the current integrated customer profile. It loads customer and address information, relationship history, account data and summary, complaints, service requests, and communication history from their owning APIs. Sections are requested independently so an unavailable section need not prevent all other sections from appearing; failures are surfaced for the affected content.

The service APIs retain ownership of their information. The unified view is composed at request time rather than by copying all service data into one shared database.

## Employee roles and authorization

The backend defines four employee roles: `Admin`, `RelationshipManager`, `SupportAgent`, and `OperationsOfficer`. The matrix below summarizes controller-level authorization in the current services. Where access is listed as “all four,” it still requires a valid authenticated employee JWT.

| Workflow / endpoints | Admin | Relationship Manager | Support Agent | Operations Officer |
|---|:---:|:---:|:---:|:---:|
| Login (`POST /api/auth/login`) | Yes | Yes | Yes | Yes |
| Customer search/read and profile create/update | Yes | Yes | Yes | Yes |
| Customer status changes | Yes | No | No | Yes |
| Read relationship history | Yes | Yes | Yes | Yes |
| Assign/end a customer relationship manager | Yes | No | No | No |
| Account and transaction endpoints | Yes | Yes | Yes | Yes |
| Complaint list/details/categories | Yes | Yes | Yes* | Yes |
| Create complaint | Yes | No | Yes | Yes |
| Assign complaint / change priority | Yes | No | No | Yes |
| Change complaint status, add notes, record resolution | Yes | No | Yes* | Yes |
| Close a complaint | Yes | No | No | Yes |
| Complaint dashboard | Yes | Yes | No | Yes |
| Service-request and communication endpoints | Yes | Yes | Yes | Yes |
| Assign/cancel service request; approve/reject request | Yes | No | No | Yes |
| Employee administration (`/api/employees/**`) | Yes | No | No | No |

`*` Complaint visibility is scoped in the service: Support Agents work within their assigned scope, while Operations Officers, Relationship Managers, and Admins can view the broader complaint set. Complaint assignment/priority changes require Operations Officer or Admin. Closing a complaint also requires one of those two roles.

The Angular route guard currently restricts the Employees screen to `Admin`; frontend guards are a navigation aid, not a security boundary. The backend remains authoritative.

## Database-per-service architecture

Each service has its own EF Core `DbContext`, migrations, and SQL Server database. The current database names and connection-string keys are:

| Service | Database | Configuration key |
|---|---|---|
| Identity | `Banking360_IdentityDb` | `ConnectionStrings:IdentityDatabase` |
| Customer | `Banking360_CustomerDb` | `ConnectionStrings:CustomerDatabase` |
| Account | `Banking360_AccountDb` | `ConnectionStrings:AccountDatabase` |
| Complaint | `Banking360_ComplaintDb` | `ConnectionStrings:ComplaintDatabase` |
| Service Request | `Banking360_ServiceRequestDb` | `ConnectionStrings:ServiceRequestDatabase` |

There are no cross-service relational foreign keys. Services keep customer and employee identifiers as references and call the owning service when a workflow needs to verify one.

## Inter-service communication and customer reference validation

`Account.API`, `Complaint.API`, and `ServiceRequest.API` call `Customer.API` over HTTP when accepting a customer reference. They forward the caller's bearer token and verify that the referenced customer exists and is active; a missing or inactive customer is rejected. `Customer.API` calls `Identity.API` to validate a relationship-manager assignment. These calls have bounded timeouts and surface dependency failures rather than silently accepting an unverified reference.

This is synchronous request/response communication. It requires the referenced service to be reachable and does not provide a distributed transaction across service databases.

## Repository structure

```text
backend/
  BankingCustomer360.slnx
  Directory.Build.props
  Directory.Packages.props
  Gateway/
    Banking.ApiGateway/       YARP gateway
  Services/
    Identity.API/              Identity and employee API
    Customer.API/              Customer and relationship API
    Account.API/               Account and transaction API
    Complaint.API/              Complaint API
    ServiceRequest.API/         Requests, approvals, communications API
  Tests/
    Identity.Tests/
    Customer.Tests/
    Account.Tests/
    Complaint.Tests/
    ServiceRequest.Tests/
frontend/
  banking-portal/               Angular application
scripts/
  start-backend.sh             Build and start the six backend processes
  start-dev.sh                 Start backend processes and Angular together
  integration-test.sh          Live gateway integration smoke suite
  start-dev.ps1                Windows development startup
docs/
  architecture.md
  api-contracts.md
  database-conventions.md
  development-workflow.md
  team-responsibilities.md
```

## Prerequisites and installation

- .NET 10 SDK.
- Node.js supported by Angular 21 and npm (the frontend lockfile is managed with npm).
- SQL Server Express, or another SQL Server instance accessible to the services.
- EF Core CLI (`dotnet-ef`) for applying or creating migrations.
- Bash (for `start-backend.sh` and `integration-test.sh`); on Windows, use Git Bash or WSL for these scripts.

Restore backend and frontend dependencies from the repository root:

```bash
dotnet restore backend/BankingCustomer360.slnx
npm --prefix frontend/banking-portal ci
```

## SQL Server Express configuration

Install/start a local SQL Server Express instance (commonly `localhost\SQLEXPRESS`) and ensure the development account can create databases or that the five databases have already been created. Configure each service's connection string in that service's User Secrets; do not commit credentials or connection strings containing passwords.

Example for a local Windows Express instance using integrated authentication:

```powershell
dotnet user-secrets set "ConnectionStrings:CustomerDatabase" "Server=localhost\SQLEXPRESS;Database=Banking360_CustomerDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true" --project backend/Services/Customer.API/Customer.API.csproj
```

Use the following key, database, and project combinations for the other services:

| Service | User Secrets key | Database | Project |
|---|---|---|---|
| Identity | `ConnectionStrings:IdentityDatabase` | `Banking360_IdentityDb` | `backend/Services/Identity.API/Identity.API.csproj` |
| Customer | `ConnectionStrings:CustomerDatabase` | `Banking360_CustomerDb` | `backend/Services/Customer.API/Customer.API.csproj` |
| Account | `ConnectionStrings:AccountDatabase` | `Banking360_AccountDb` | `backend/Services/Account.API/Account.API.csproj` |
| Complaint | `ConnectionStrings:ComplaintDatabase` | `Banking360_ComplaintDb` | `backend/Services/Complaint.API/Complaint.API.csproj` |
| Service Request | `ConnectionStrings:ServiceRequestDatabase` | `Banking360_ServiceRequestDb` | `backend/Services/ServiceRequest.API/ServiceRequest.API.csproj` |

If using SQL authentication, keep its username and password in local secrets, not in source control. `TrustServerCertificate=True` is shown only for local development; configure and validate TLS properly outside a local environment.

## JWT and User Secrets configuration

The five APIs and the gateway must use the same JWT issuer, audience, and signing key. The services require an HS256 signing key of at least 32 UTF-8 bytes and a positive token lifetime. Each project has its own User Secrets store; set values separately for all five API projects and the gateway project. Never put a real signing key or password in this README, appsettings files, or Git.

Example (replace the signing-key placeholder locally with a randomly generated value of at least 32 UTF-8 bytes):

```powershell
dotnet user-secrets set "Jwt:Issuer" "Banking360.Identity" --project backend/Services/Identity.API/Identity.API.csproj
dotnet user-secrets set "Jwt:Audience" "Banking360.Client" --project backend/Services/Identity.API/Identity.API.csproj
dotnet user-secrets set "Jwt:SigningKey" "<replace-with-a-random-key-of-at-least-32-UTF8-bytes>" --project backend/Services/Identity.API/Identity.API.csproj
```

Repeat those three settings for `Customer.API`, `Account.API`, `Complaint.API`, `ServiceRequest.API`, and `backend/Gateway/Banking.ApiGateway/Banking.ApiGateway.csproj`, using each project's `.csproj` path shown in the repository tree. Use the same values in all six projects.

In Development, `Identity.API` seeds an administrator only when no administrator exists. Configure `AdminSeed:Password`, `AdminSeed:EmployeeCode`, `AdminSeed:FullName`, and `AdminSeed:Email` in Identity's User Secrets for a local first run; the seed password must meet the API's minimum length requirement. Choose your own local values and do not publish them.

## EF Core migrations for all five databases

The services have separate contexts and existing migrations. From the repository root, apply each service's migrations after configuring its connection string:

```bash
dotnet ef database update --project backend/Services/Identity.API/Identity.API.csproj --startup-project backend/Services/Identity.API/Identity.API.csproj --context IdentityDbContext
dotnet ef database update --project backend/Services/Customer.API/Customer.API.csproj --startup-project backend/Services/Customer.API/Customer.API.csproj --context CustomerDbContext
dotnet ef database update --project backend/Services/Account.API/Account.API.csproj --startup-project backend/Services/Account.API/Account.API.csproj --context AccountDbContext
dotnet ef database update --project backend/Services/Complaint.API/Complaint.API.csproj --startup-project backend/Services/Complaint.API/Complaint.API.csproj --context ComplaintDbContext
dotnet ef database update --project backend/Services/ServiceRequest.API/ServiceRequest.API.csproj --startup-project backend/Services/ServiceRequest.API/ServiceRequest.API.csproj --context ServiceRequestDbContext
```

To add a migration after changing one service's data model, use `dotnet ef migrations add MigrationName` with that service's project as both `--project` and `--startup-project`, and its context from the table above. Keep migrations scoped to the owning service.

## Start the backend

After configuring JWT, database connection strings, the Development administrator seed values, and applying migrations, run the existing Bash script from the repository root:

```bash
./scripts/start-backend.sh
```

The script sets the Development environment, builds `backend/BankingCustomer360.slnx`, then starts Identity, Customer, Account, Complaint, Service Request, and the gateway on their configured local ports. Press `Ctrl+C` to stop the script and the processes it started. It does not start Angular or apply database migrations.

## Start Angular

In another terminal, from the repository root:

```bash
npm --prefix frontend/banking-portal start
```

Open [http://localhost:4200](http://localhost:4200). The Angular development proxy and environment configuration send `/api` requests to `http://localhost:5000/api`.

## API Gateway routes and service ports

| Gateway path | Destination |
|---|---|
| `POST /api/auth/login` | Identity.API :5005 (anonymous login route) |
| `/api/auth/**` | Identity.API :5005 |
| `/api/employees/**` | Identity.API :5005 |
| `/api/customers/**` | Customer.API :5001 |
| `/api/accounts/**`, `/api/transactions/**` | Account.API :5002 |
| `/api/complaints/**` | Complaint.API :5003 |
| `/api/service-requests/**`, `/api/approvals/**`, `/api/communications/**` | ServiceRequest.API :5004 |

All business routes other than the login route require an authenticated employee at the gateway; service-level authorization is also applied. Gateway health is available at `GET /health`. Per-service health checks are exposed via `GET /gateway/health/identity`, `/customer`, `/account`, `/complaint`, and `/service-request` (each suffix is part of the full `/gateway/health/...` path).

| Component | Local URL |
|---|---|
| Angular | `http://localhost:4200` |
| YARP API Gateway | `http://localhost:5000` |
| Customer.API | `http://localhost:5001` |
| Account.API | `http://localhost:5002` |
| Complaint.API | `http://localhost:5003` |
| ServiceRequest.API | `http://localhost:5004` |
| Identity.API | `http://localhost:5005` |

## API documentation and Swagger

In the Development environment, each API enables Swagger UI and OpenAPI. Browse directly to:

- `http://localhost:5001/swagger` — Customer.API
- `http://localhost:5002/swagger` — Account.API
- `http://localhost:5003/swagger` — Complaint.API
- `http://localhost:5004/swagger` — ServiceRequest.API
- `http://localhost:5005/swagger` — Identity.API

The gateway proxies the business API routes listed above; Swagger UI is served by each API, not by a gateway-wide Swagger page. Authenticated endpoints require a valid bearer token.

## Testing commands and verified results

Run the backend xUnit projects:

```bash
dotnet test backend/BankingCustomer360.slnx
```

**Historical backend result:** 29 automated backend tests were previously recorded as successful. **Rerun for this README:** the command completed successfully with 29 passed and 0 failed: Account (1), Complaint (25), Customer (1), Identity (1), and ServiceRequest (1).

Run the Angular unit tests and production build:

```bash
npm --prefix frontend/banking-portal run test -- --watch=false
npm --prefix frontend/banking-portal run build
```

**Verified for this README:** Angular tests passed (2 test files, 6 tests). The production build completed successfully; Angular reported two component stylesheet budget warnings for the Service Requests and Complaints placeholder styles.

The live gateway smoke suite requires all backend services, configured databases, and an administrator bearer token exported as `TOKEN`:

```bash
./scripts/integration-test.sh
```

**Historical integration result:** 34 live integration smoke tests were previously reported successful. That suite was not rerun while preparing this README; the historical count is not a claim about the current live environment.

## Hackathon demonstration workflow

1. Start SQL Server, apply migrations, configure local secrets, and launch the backend and Angular portal.
2. Sign in with an administrator account provisioned for the local demo. Do not rely on credentials embedded in source or documentation.
3. Create or select a customer, review the profile and relationship history, and assign an active Relationship Manager.
4. Review the customer's account summary and transaction-history records; clarify that these are CRM data and not live transaction processing.
5. Demonstrate the complaint lifecycle: create, assign, update priority/status, add notes, and record a resolution using an authorized role.
6. Submit a service request, demonstrate approval or rejection as an Admin or Operations Officer, and record a communication-history entry.
7. Demonstrate employee administration with an Admin account.

The customer overview is the primary integrated portal demonstration. Several other portal routes remain placeholders; for those workflows, use the service APIs through the gateway or each API's Development Swagger UI.

## Security considerations

- Keep JWT signing keys, seed passwords, and database credentials in .NET User Secrets or an appropriately protected secret store.
- Use a unique random signing key with at least 32 UTF-8 bytes locally, and keep issuer, audience, and key consistent across the gateway and APIs.
- The gateway validates JWTs, restricts CORS to configured explicit origins, adds a correlation ID, and removes untrusted identity headers. APIs perform their own token and authorization checks.
- Identity login is rate-limited. Backend authorization—not Angular visibility or route guards—must be treated as the security boundary.
- Local HTTP and local SQL Server certificate-trust settings are for development only. Use HTTPS, managed secrets, least-privilege database access, and deployment-specific CORS/TLS settings in any hosted environment.
- Do not use real customer data, real account credentials, or real banking transactions in a hackathon demonstration.

## Known limitations and future enhancements

- The Angular application currently has a working login flow and an integrated Customer 360 profile, but dashboard, customer-list, account/transaction, complaint, service-request, communications, and employee areas are still placeholder screens.
- Communication entries are stored as history; external messaging providers are not integrated.
- Account and transaction data are CRM/demo records. The platform does not connect to a core banking system or execute transfers, deposits, withdrawals, or payments.
- Inter-service reference validation uses synchronous HTTP calls. A referenced service outage can prevent workflows that depend on that validation; there is no event-bus integration or distributed transaction coordinator.
- Local execution depends on SQL Server, correct User Secrets, migrations, and all required services being available.
- Potential future work includes completing the remaining Angular screens, adding broader automated integration coverage and deployment-specific operational controls, and integrating approved bank systems only through appropriately secured contracts.

## Team contributions and repository evidence

The repository supports functional-area attribution through service, frontend, and test-project structure, but it does not establish verified individual contributor names. This README therefore avoids assigning names or inventing per-person contributions.

| Evidence in repository | Contribution area |
|---|---|
| `backend/Services/Customer.API`, `frontend/banking-portal/src/app/features/customers`, `backend/Tests/Customer.Tests` | Customer profiles, addresses, relationships, and Customer 360 |
| `backend/Services/Account.API`, `frontend/banking-portal/src/app/features/accounts`, `backend/Tests/Account.Tests` | Account visibility and transaction history |
| `backend/Services/Complaint.API`, `frontend/banking-portal/src/app/features/complaints`, `backend/Tests/Complaint.Tests` | Complaint management |
| `backend/Services/ServiceRequest.API`, `frontend/banking-portal/src/app/features/service-requests`, `frontend/banking-portal/src/app/features/communications`, `backend/Tests/ServiceRequest.Tests` | Service requests, approvals, and communication history |
| `backend/Services/Identity.API`, `frontend/banking-portal/src/app/features/employees`, `backend/Tests/Identity.Tests` | Authentication and employee administration |
| `backend/Gateway/Banking.ApiGateway`, `docs/`, `scripts/` | Gateway, architecture documentation, and development/integration workflows |

For additional implementation conventions and team-area notes, see [docs/team-responsibilities.md](docs/team-responsibilities.md), [docs/architecture.md](docs/architecture.md), and [docs/development-workflow.md](docs/development-workflow.md).
