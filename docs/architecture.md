# Architecture

The platform uses five ASP.NET Core services, one YARP gateway, and one Angular application.

```mermaid
flowchart LR
  Angular[Angular Portal] --> Gateway[YARP API Gateway]
  Gateway --> Identity[Identity.API]
  Gateway --> Customer[Customer.API]
  Gateway --> Account[Account.API]
  Gateway --> Complaint[Complaint.API]
  Gateway --> Requests[ServiceRequest.API]
  Identity --> IdentityDb[(IdentityDb)]
  Customer --> CustomerDb[(CustomerDb)]
  Account --> AccountDb[(AccountDb)]
  Complaint --> ComplaintDb[(ComplaintDb)]
  Requests --> RequestDb[(ServiceRequestDb)]
```

All services keep database state isolated and validate the same JWT issuer, audience, signing key, and role claims.
