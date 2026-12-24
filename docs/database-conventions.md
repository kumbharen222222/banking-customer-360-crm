# Database Conventions

- SQL Server Express locally; databases use the `Banking360_*Db` names.
- One DbContext and logical database per service.
- No cross-service database access or foreign keys.
- Use GUID primary keys and UTC timestamps.
- Use `CustomerId` for the common customer identifier.
- Use explicit decimal precision for monetary values.
- Manage schemas with EF Core migrations.
- Phase 1 does not create databases or run migrations automatically.
