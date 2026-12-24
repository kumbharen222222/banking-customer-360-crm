# Banking.ApiGateway

YARP Reverse Proxy API Gateway for the **Banking Customer 360 & Relationship Management Platform**.

## Architecture & Purpose

`Banking.ApiGateway` runs on `http://localhost:5000` and acts as the single HTTP entry point for the planned Angular frontend (`http://localhost:4200`). It provides:

- Centralized reverse proxy routing to all five microservices using **YARP 2.3.0**
- Stateless **HS256 JWT validation** for protected business routes (issued by `Identity.API`)
- Forwarding of the original `Authorization: Bearer <token>` header so downstream services keep their own authentication, RBAC, and (in `Identity.API`) revocation enforcement
- Stripping of untrusted client-supplied identity/role headers (`X-Employee-Id`, `X-User-Role`, etc.)
- Strict CORS policy (`AngularFrontend`) allowing only `http://localhost:4200` (configurable)
- Correlation ID propagation (`X-Correlation-ID`) and safe Serilog request logging (no passwords, JWTs, query strings, or request/response bodies)
- Public gateway health endpoint (`GET /health`) and graceful RFC 7807 `ProblemDetails` responses (`502 Bad Gateway` / `504 Gateway Timeout`) when downstream services are unavailable or time out
- **No automatic retries** on proxied requests, protecting non-idempotent banking operations

## Route-to-Service Mapping

All business routes preserve the original HTTP method, path, query string, request body, response body, and downstream status code.

| Route ID | Match Path | Methods | Cluster ID | Default Destination | Auth Policy | Path Transform |
|---|---|---|---|---|---|---|
| `identity-auth-login-route` | `/api/auth/login` | `POST` | `identity-cluster` | `http://localhost:5005` | `anonymous` | None |
| `identity-auth-route` | `/api/auth/{**catch-all}` | Any | `identity-cluster` | `http://localhost:5005` | `AuthenticatedEmployee` | None |
| `identity-employees-route` | `/api/employees/{**catch-all}` | Any | `identity-cluster` | `http://localhost:5005` | `AuthenticatedEmployee` | None |
| `customers-route` | `/api/customers/{**catch-all}` | Any | `customer-cluster` | `http://localhost:5001` | `AuthenticatedEmployee` | None |
| `accounts-route` | `/api/accounts/{**catch-all}` | Any | `account-cluster` | `http://localhost:5002` | `AuthenticatedEmployee` | None |
| `transactions-route` | `/api/transactions/{**catch-all}` | Any | `account-cluster` | `http://localhost:5002` | `AuthenticatedEmployee` | None |
| `complaints-route` | `/api/complaints/{**catch-all}` | Any | `complaint-cluster` | `http://localhost:5003` | `AuthenticatedEmployee` | None |
| `service-requests-route` | `/api/service-requests/{**catch-all}` | Any | `service-request-cluster` | `http://localhost:5004` | `AuthenticatedEmployee` | None |
| `approvals-route` | `/api/approvals/{**catch-all}` | Any | `service-request-cluster` | `http://localhost:5004` | `AuthenticatedEmployee` | None |
| `communications-route` | `/api/communications/{**catch-all}` | Any | `service-request-cluster` | `http://localhost:5004` | `AuthenticatedEmployee` | None |
| `identity-health-route` | `/gateway/health/identity` | `GET` | `identity-cluster` | `http://localhost:5005` | `anonymous` | `/health` |
| `customer-health-route` | `/gateway/health/customer` | `GET` | `customer-cluster` | `http://localhost:5001` | `anonymous` | `/health` |
| `account-health-route` | `/gateway/health/account` | `GET` | `account-cluster` | `http://localhost:5002` | `anonymous` | `/health` |
| `complaint-health-route` | `/gateway/health/complaint` | `GET` | `complaint-cluster` | `http://localhost:5003` | `anonymous` | `/health` |
| `service-request-health-route` | `/gateway/health/service-request` | `GET` | `service-request-cluster` | `http://localhost:5004` | `anonymous` | `/health` |

Gateway-hosted endpoints:

| Method | Path | Auth | Description |
|---|---|---|---|
| `GET` | `/health` | Anonymous | Gateway liveness JSON (`service`, `status`, `timestampUtc`) |
| `GET` | `/gateway/info` | Anonymous | Gateway metadata (`service`, `status`) |

## Required Configuration, User Secrets & Environment Variables

The gateway **fails fast on startup** if `Jwt:Issuer`, `Jwt:Audience`, or `Jwt:SigningKey` is missing, uses a placeholder (`configure-in-user-secrets`), or if `Jwt:SigningKey` is shorter than **32 UTF-8 bytes**.

### Local User Secrets (recommended for development)

Use the **exact same** `Jwt:SigningKey` configured in `Identity.API` and the other microservices:

```powershell
dotnet user-secrets set "Jwt:SigningKey" "<same-random-key-at-least-32-utf8-bytes>" --project backend/Gateway/Banking.ApiGateway/Banking.ApiGateway.csproj
```

### Environment Variables

| Variable | Required | Default (`appsettings.json`) | Notes |
|---|---|---|---|
| `Jwt__SigningKey` | Yes (if not in User Secrets) | `""` | Must be at least 32 UTF-8 bytes; must match `Identity.API` |
| `Jwt__Issuer` | No | `Banking360.Identity` | Expected token issuer |
| `Jwt__Audience` | No | `Banking360.Client` | Expected token audience |
| `Cors__AllowedOrigins__0` | No | `http://localhost:4200` | Explicit origin URL; `*` is rejected at startup |
| `ReverseProxy__Clusters__identity-cluster__Destinations__identity-1__Address` | No | `http://localhost:5005` | `Identity.API` base URL |
| `ReverseProxy__Clusters__customer-cluster__Destinations__customer-1__Address` | No | `http://localhost:5001` | `Customer.API` base URL |
| `ReverseProxy__Clusters__account-cluster__Destinations__account-1__Address` | No | `http://localhost:5002` | `Account.API` base URL |
| `ReverseProxy__Clusters__complaint-cluster__Destinations__complaint-1__Address` | No | `http://localhost:5003` | `Complaint.API` base URL |
| `ReverseProxy__Clusters__service-request-cluster__Destinations__service-request-1__Address` | No | `http://localhost:5004` | `ServiceRequest.API` base URL |
| `ReverseProxy__Clusters__<cluster-id>__HttpRequest__ActivityTimeout` | No | `00:00:30` | Downstream request timeout (`hh:mm:ss`) |

## Local Startup Instructions

From the repository root:

```powershell
# 1. Configure the shared JWT signing key (must match Identity.API)
dotnet user-secrets set "Jwt:SigningKey" "<same-random-key-at-least-32-utf8-bytes>" --project backend/Gateway/Banking.ApiGateway/Banking.ApiGateway.csproj

# 2. Restore & build
dotnet restore backend/Gateway/Banking.ApiGateway/Banking.ApiGateway.csproj
dotnet build backend/Gateway/Banking.ApiGateway/Banking.ApiGateway.csproj --no-restore

# 3. Run the gateway on http://localhost:5000
dotnet run --project backend/Gateway/Banking.ApiGateway/Banking.ApiGateway.csproj --launch-profile http
```

For end-to-end requests, also start the five microservices using their `http` launch profiles (`5001`–`5005`) with their own databases and matching `Jwt:SigningKey`.

## Authentication Flow

1. Client calls `POST http://localhost:5000/api/auth/login` (anonymous route) with employee email and password.
2. Gateway proxies the request to `Identity.API` (`http://localhost:5005/api/auth/login`), which returns an HS256 JWT (`iss=Banking360.Identity`, `aud=Banking360.Client`).
3. Client includes `Authorization: Bearer <token>` on protected requests.
4. Gateway validates signature, `HS256` algorithm, issuer, audience, lifetime, and expiration requirement (`ClockSkew = Zero`).
5. Gateway strips untrusted identity/role headers (`X-Employee-Id`, `X-Employee-Code`, `X-Employee-Role`, `X-User-Id`, `X-User-Role`, `X-Roles`, `X-Authenticated-User`, `X-Identity-Id`, `X-Auth-User`, `X-Forwarded-User`, `X-Forwarded-Role`, `X-Forwarded-Roles`), sets `X-Correlation-ID`, and forwards the original `Authorization` bearer token downstream.
6. Downstream microservices execute their own JWT validation and role-based access control.

## CORS Configuration

- Policy name: `AngularFrontend`
- Allowed origin: `http://localhost:4200` (configured under `Cors:AllowedOrigins`; wildcard `*` is rejected at startup)
- Allowed methods: `GET`, `POST`, `PUT`, `PATCH`, `DELETE`, `OPTIONS`
- Allowed headers: `Authorization`, `Content-Type`, `Accept`, `X-Correlation-ID`, `X-Requested-With`
- Exposed headers: `X-Correlation-ID`
- Credentials: disabled (authentication uses `Authorization: Bearer` headers, not cookies)

Middleware order ensures `UseRouting()` → `UseCors("AngularFrontend")` → `UseAuthentication()` → `UseAuthorization()` → endpoints/YARP, so preflight `OPTIONS` requests succeed without requiring a JWT.

## Testing Instructions

Open [Banking.ApiGateway.http](./Banking.ApiGateway.http) in VS Code (REST Client) or Visual Studio/Rider HTTP Client to exercise all 15 scenarios (health, login, profile, customers, accounts, transactions, complaints, service requests, approvals, communications, missing/invalid JWT, unknown route, unavailable downstream service, and CORS preflight).

Run builds and automated tests:

```powershell
dotnet build backend/Gateway/Banking.ApiGateway/Banking.ApiGateway.csproj
dotnet build backend/BankingCustomer360.slnx
dotnet test backend/BankingCustomer360.slnx
```

## Known Limitations & Downstream Integration Notes

1. **No immediate token revocation at the gateway**: Gateway JWT validation is stateless (signature, issuer, audience, HS256, expiry). It does **not** query `Identity.API` to check `TokenVersion` or `IsActive`. Revocation is immediately enforced only by `Identity.API` itself (for `/api/auth/*` and `/api/employees/*`).
2. **`Complaint.API` claim & role mismatch**: `Identity.API` emits `ClaimTypes.NameIdentifier` and `ClaimTypes.Role` with enum values (`Admin`, `RelationshipManager`, `SupportAgent`, `OperationsOfficer`). `Complaint.API` sets `MapInboundClaims = false`, `NameClaimType = "sub"`, `RoleClaimType = "role"`, and enforces SRS role labels (`Customer Service Agent`, `Complaint Supervisor`, `Authorized Manager`, `System Administrator`). Tokens from `Identity.API` will be rejected by `Complaint.API` until aligned.
3. **`Account.API` lacks list-all endpoint and fail-fast JWT check**: `Account.API` does not expose `GET /api/accounts`; use `GET /api/accounts/customer/{id}` or `GET /api/accounts/customer/{id}/summary`. Additionally, `Account.API` skips configuring `TokenValidationParameters` when `Jwt:SigningKey` is empty or placeholder, and lacks a `<UserSecretsId>` in its `.csproj`.
4. **Shared IP for `Identity.API` login rate limiting**: `Identity.API` rate-limits `POST /api/auth/login` by `RemoteIpAddress` (5 requests/min). Behind the gateway, all clients share the gateway's IP unless forwarded-header handling is configured safely in `Identity.API`.
5. **HTTPS redirection in downstream services**: All five services call `UseHttpsRedirection()`. Running them with the `https` profile while the gateway targets `http://localhost:500x` will cause redirect issues. Use the `http` launch profile for local gateway testing, or configure TLS termination and HTTPS downstream URLs for production.
6. **Non-Development `RequireHttpsMetadata`**: Both the gateway and downstream services set `RequireHttpsMetadata = !env.IsDevelopment()`. Outside Development, ensure TLS is terminated properly.
7. **HTTP only in local development**: `launchSettings.json` exposes `http://localhost:5000`; use HTTPS in non-local environments.
