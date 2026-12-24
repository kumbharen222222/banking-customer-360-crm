# Banking Customer 360 & Relationship Management

Phase 1 provides the shared .NET 10 microservices scaffold, YARP API gateway, Angular portal, test projects, CI, and team documentation for a banking CRM application.

## Technology stack

- ASP.NET Core Web API, C#, .NET 10
- Angular 21 and TypeScript
- SQL Server Express and Entity Framework Core
- JWT Bearer authentication
- YARP reverse proxy
- OpenAPI/Swagger, Serilog
- xUnit and GitHub Actions

## Architecture

```mermaid
flowchart LR
  Portal[Angular Portal] --> Gateway[YARP Gateway]
  Gateway --> Identity[Identity.API]
  Gateway --> Customer[Customer.API]
  Gateway --> Account[Account.API]
  Gateway --> Complaint[Complaint.API]
  Gateway --> Request[ServiceRequest.API]
```

See [architecture](docs/architecture.md) for service and database boundaries.

## Prerequisites

- .NET 10 SDK
- Node.js 22 and npm
- Angular CLI
- SQL Server Express or another configurable SQL Server instance

## Install

```powershell
dotnet restore backend/BankingCustomer360.slnx
npm --prefix frontend/banking-portal ci
```

## Run locally

PowerShell:

```powershell
./scripts/start-dev.ps1
```

Bash:

```bash
./scripts/start-dev.sh
```

Stop the script or terminal processes started by the script. It does not terminate unrelated applications.

## Ports

| Project | Port |
|---|---:|
| Banking.ApiGateway | 5000 |
| Customer.API | 5001 |
| Account.API | 5002 |
| Complaint.API | 5003 |
| ServiceRequest.API | 5004 |
| Identity.API | 5005 |
| banking-portal | 4200 |

## JWT configuration

Configure the same issuer, audience, and signing key in every API using .NET User Secrets or environment variables. No real key is committed.

```powershell
dotnet user-secrets set "Jwt:SigningKey" "<long-random-development-key>" --project backend/Services/Identity.API/Identity.API.csproj
```

Repeat the signing key, issuer, and audience for each service using the same values.

## Test and build

```powershell
dotnet build backend/BankingCustomer360.slnx
dotnet test backend/BankingCustomer360.slnx --no-build
npm --prefix frontend/banking-portal run build
```

## Repository layout

```text
backend/Services/      Independent business APIs
backend/Gateway/       YARP reverse proxy
backend/Tests/         xUnit projects
frontend/banking-portal/
scripts/
docs/
.github/
```

## Phase 2

Students begin by implementing only their assigned service models, EF migrations, controllers, and Angular feature pages. Identity and gateway changes must be team-coordinated.
