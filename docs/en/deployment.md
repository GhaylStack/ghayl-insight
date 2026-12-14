# Deployment

Rehearse a database upgrade on disposable tenant copies before considering a rollout.

## Migration review

`InsightDbContext` · `InitialInsight` · `src/Host/GhaylInsight.Migrations.PostgreSQL/Insight`

The preparation workflow generates the migration via scripts/migration-plan.json. Review the resulting SQL and model snapshot before deployment.

Back up the tenant catalog and every affected tenant database. Test a restore with matching application binaries. Keep secrets in the deployment secret store. Run the one-shot migrator with DDL privileges and the API with a separate restricted identity.

```sh
dotnet run --project src/Host/GhaylInsight.DbMigrator -c Release
```

## Verification and rollback

Run the migrator again and verify no pending migrations. Review role grants before testing.

`Permissions.Insight.Records.View` · `Permissions.Insight.Records.Manage`

Use the three rows in the user guide. Confirm the draft is excluded and posted revenue totals OMR 1.750.

If verification fails, stop writes. Preserve current data, reconcile changes after the backup and restore the matching application and database versions. Compare tenant record counts and access checks before reopening.

## Recovery rehearsal

Use a separate, empty restoration database. Configure the PostgreSQL client through the approved secret store. Keep dumps encrypted and outside the source tree. Replace the example database names with disposable copies.

```sh
pg_dump -Fc -d insightqa -f insightqa.dump
createdb restored
pg_restore --exit-on-error -d restored insightqa.dump
dotnet run --project src/Host/GhaylInsight.DbMigrator -c Release -- list-pending
```

Compare Records, ReportEvents and the migration ledger on both databases. Verify ownership, shared grant revocation, displayed totals and downloads before cutover. Test /health/live and /health/ready and verify the Insight schema separately. Readiness does not list a dedicated Insight probe. If a pre-release schema exists, reconcile its provenance first. Never assign unscoped rows to an arbitrary unit. Rolling down InitialInsight drops both tables.
