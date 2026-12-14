# Architecture

The tenant dashboard calls versioned ASP.NET Core endpoints in one modular application.

## Request path

1. `/insight` → `clients/dashboard/src/pages/insight.tsx`
2. `GET /api/v1/insight/records` · `POST /api/v1/insight/records`
3. `src/Modules/Insight/Modules.Insight` → `InsightDbContext` → PostgreSQL 18.7

List pages contain up to 20 records.

## Permissions and storage

`Permissions.Insight.Records.View` · `Permissions.Insight.Records.Manage`

Use a non-root tenant without impersonation. Assign the role permissions and live grants for one active organizational unit. Reports start private. Sharing grants read access only to authorized viewers of that unit.

PostgreSQL enforces uniqueness of the normalized code per owner within the tenant. New records use version 0. After HTTP 409 fetch the latest version and review the intended operation before retrying.

The API and DbMigrator share module registration. Apply migrations through DbMigrator. Use Contracts for cross-module references.

[GitHub](https://github.com/GhaylStack/ghayl-insight/tree/preview/src/Modules/Insight) · [Development](development.md)
