# Ghayl Insight

An authorized analyst pastes one approved sales extract and saves a regional revenue snapshot.

Choose JUNE-26, start 2026-06-01 inclusive and end 2026-07-01 exclusive. Paste these rows without a header.

```text
2026-06-01,Muscat,posted,OMR,1250
2026-06-02,Dhofar,posted,OMR,500
2026-06-03,Muscat,draft,OMR,9000
```

Expect OMR 1.750. The chart shows each region’s share. Amounts are whole baisa from zero through one billion per row. The fixed metric posted-omr-v1 excludes drafts. Regions match exactly after trimming. Do not use commas inside fields. The input limit is 64,000 characters, 1,000 rows and 50 result groups.

The stored report includes grouped sums, counts, filters and import time. Raw rows are discarded. Refresh with a new report code. Import time does not prove data freshness. No SQL, live connections, file parsing, refunds or currency conversion.

## Access and persistence

Open `/insight` in the tenant dashboard. Grant `Permissions.Insight.Records.View` for listing, and also grant `Permissions.Insight.Records.Manage` to operators. GET and POST at `/api/v1/insight/records` enforce View and Manage respectively. Records are tenant-wide. Do not use this release for department-restricted data. Root access and writes while impersonating are rejected.

Use 1–64 ASCII letters, digits, hyphens or underscores for codes. The service trims and uppercases codes. PostgreSQL enforces uniqueness per tenant. The dashboard lists 20 records per page. New records begin with request version 0. A duplicate or stale save returns 409. Refresh and review the current state before resubmitting. Dates follow Asia/Muscat.

## Deployment and checks

Verify that the generated migration and snapshot for `InsightDbContext` are present in the PostgreSQL project. Review SQL for the new `insight` schema, Records table and tenant/code index. No backfill or starter rows are required. Back up each affected tenant database, rehearse restoration, then run DbMigrator with schema privileges on an isolated copy. Repeat the upgrade and confirm no pending changes. To roll back, stop writes, restore the backup with its matching application version and verify row counts before reopening.

Run the Insight.Tests project, architecture tests and the dashboard tests under `tests/insight`. Browser permission tests mock API responses. Separately test two tenants with identical codes, simultaneous requests at one version and Arabic RTL at mobile width in both themes. This guide describes expected behavior. Live database, browser and migration acceptance are pending.

Run the HTTP suite against the isolated Testcontainers fixture. It creates two tenants, checks anonymous and unprivileged access, repeats the same code across tenants and reloads the persisted result.

```sh
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~ProductBoundaryTests"
```
