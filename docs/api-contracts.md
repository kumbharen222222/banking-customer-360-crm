# Proposed API Contracts

| Gateway path | Service |
|---|---|
| `/api/auth/**` | Identity.API |
| `/api/employees/**` | Identity.API |
| `/api/customers/**` | Customer.API |
| `/api/accounts/**` and `/api/transactions/**` | Account.API |
| `/api/complaints/**` | Complaint.API |
| `/api/service-requests/**` and `/api/communications/**` | ServiceRequest.API |

Business endpoints are intentionally not implemented in Phase 1. `/health` and `/api/info` are available on each service.
