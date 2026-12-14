# Ghayl Insight

An authorized analyst pastes one approved sales extract and saves a regional revenue snapshot.

Choose JUNE-26, start 2026-06-01 inclusive and end 2026-07-01 exclusive. Paste these rows without a header.

```text
2026-06-01,Muscat,posted,OMR,1250
2026-06-02,Dhofar,posted,OMR,500
2026-06-03,Muscat,draft,OMR,9000
```

Expect OMR 1.750. The chart shows each region’s share. Amounts are whole baisa from zero through one billion per row. The fixed metric posted-omr-v1 excludes drafts. Regions match exactly after trimming. Do not use commas inside fields. The input limit is 64,000 characters, 1,000 rows and 50 result groups.

The stored report includes grouped sums, counts, filters and import time. Raw rows are discarded. Choose Refresh source to create a new revision under the same code. Import time does not prove data freshness. The optional read-only feed below also accepts operator-managed extracts. SQL, live database queries, refunds and currency conversion are outside this workflow.

## Access and persistence

Open `/insight` in the tenant dashboard. Grant `Permissions.Insight.Records.View` for listing, and also grant `Permissions.Insight.Records.Manage` to operators. GET requires View. POST requires both View and Manage. Use an active unit with matching organizational grants. Root and impersonated requests are denied. Only the owner can replace or share a report.

Use 1–64 ASCII letters, digits, hyphens or underscores for codes. The service trims and uppercases codes. PostgreSQL enforces uniqueness per owner and tenant. The dashboard lists 20 records per page. New records begin with request version 0. A duplicate or stale save returns 409. Refresh and review the current state before resubmitting. Dates follow Asia/Muscat.

## Deployment and checks

Verify that the generated migration and snapshot for `InsightDbContext` are present in the PostgreSQL project. Review SQL for the new `insight` schema, Records table and tenant/owner/code index. No backfill or starter rows are required. Back up each affected tenant database, rehearse restoration, then run DbMigrator with schema privileges on an isolated copy. Repeat the upgrade and confirm no pending changes. To roll back, stop writes, restore the backup with its matching application version and verify row counts before reopening.

Run the Insight.Tests project, architecture tests and the dashboard tests under `tests/insight`. Browser permission tests mock API responses. Separately test two tenants with identical codes, simultaneous requests at one version and Arabic RTL at mobile width in both themes. This guide describes expected behavior. Live database, browser and migration acceptance are pending.

Run the HTTP suite against the isolated Testcontainers fixture. It creates two tenants, checks anonymous and unprivileged access, repeats the same code across tenants and reloads the persisted result.

```sh
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~ProductBoundaryTests"
```

## Dashboard and source approval

Select the unit before pasting. An authorized operator reviews and approves one extract for one unit. Never combine units in a file. The five fields have no unit identifier, so the server cannot detect misclassified input. The operator may supply the source time in Muscat. A missing time stays unknown. A SHA-256 fingerprint of the trimmed extract with LF line endings identifies its contents. Import time is server time.

Select posted revenue (`posted-omr-v1`) or posted row count (`posted-count-v1`) to order the two tiles and choose the bar measure. Add an optional note and region. The saved period and region initialize both tiles. Apply temporary filters to both, or reset to the saved filters. Sharing authorizes the entire version, including other periods and regions in its daily aggregates. Filters do not restrict access. A report link grants no permission.

Use the version list to reopen an earlier successful import as its owner. The menu covers the latest ten events. Validation failure on refresh preserves the previous result. The export contains only the current filtered regional aggregates, with quoted names, integer baisa, three decimal OMR places, dates, metric and fingerprint. Spreadsheet-sensitive leading characters receive an apostrophe. Keep downloaded files under your organization's retention policy. Revoking access does not erase prior downloads.

## API

Use the authenticated tenant client with base path `/api/v1/insight/records`. GET supports `page` and optional `reportId`. POST accepts `code`, `version`, `unitId`, `action` and `shared`. For `save` or `refresh`, provide `metric`, `dimension` set to `region`, `from`, `until`, `text` and optionally `note`, `region` and `sourceAt` with UTC offset. The `share` action only changes visibility. GET `/{id}?revision=1` reads the selected revision. GET `/{id}/csv?revision=1` requires the current revision. Both accept period and region filters. A 404 may mean access was withdrawn. A 422 indicates invalid input. Review the source before retrying.

## Connect an approved sales feed

An operator sets the API environment variable `Insight__FeedDirectory` to an absolute, dedicated directory outside the web root. Give the API read-only access and restrict writing to the approved publisher. Keep the directory and its parents free of links. The dashboard never supplies a path, credentials or URL. Leaving this setting empty disables the feed and suspends scans. No migration is needed. The existing PostgreSQL report JSON stores the schedule, and the report events retain revision history.

Supply two headerless UTF-8 files per unit. Their common filename stem is the uppercase SHA-256 hex digest of the exact UTF-8 tenant ID, a hyphen, then the lowercase unit UUID without dashes. Append `.sales.csv` for five-field rows as above with a region key in column two. Append `.regions.csv` for unique `key,region name` pairs. For synthetic data, run this command from the repository with the actual absolute directory, tenant and unit.

```sh
node scripts/prepare-insight-feed.mjs /srv/insight-feed acme UNIT-UUID
```

Open **Read-only sales feed**. Choose a new private report or one of your private reports on the page. Select the unit, June 1 through July 1 exclusive in 2026 and a frequency. Choose **Review region mapping**. In the sample, M1 and M2 both map to Muscat. Five source rows produce four posted rows across three regions and OMR 2,730.000. Compare all mappings and the filtered totals before choosing **Approve mapping and run**. Each source key, including drafts, must resolve exactly once. Duplicate or missing keys reject the entire join. The service checks counts and sums before filtering. Review again if either input changes before approval.

### Scheduling and recovery

Choose once, hourly, daily or weekly. A scheduled delivery is a new private dashboard revision for the owner. There is no mail, webhook or recipient list. Pause before sharing. The API scans up to 40 due reports per active tenant each minute. Each successful run schedules its successor from the scan time and coalesces missed intervals. A version conflict prevents two workers committing the same run. Allow at least one scan after restart.

Every run rechecks the owner's active account, both permissions and the active unit. Access denial or a changed mapping stops the schedule. Missing, malformed or inaccessible input leaves the previous totals visible, retries after 5 and 15 minutes, then stops. Correct the source or access and review again. Expand the report feed details to inspect both SHA-256 fingerprints, approval time and run origin. Publish extracts by atomic replacement. Pause schedules before changing both files together.

The records POST supports `feed: true`, `shared: false` and `intervalHours` of 0, 1, 24 or 168. Omit text and sourceAt. Send the normal save or refresh definition for a preview, then repeat with the returned `approval`. Use action `pause` with the current code, unit and version to disable the schedule.

## Compare reports

On the full report list, choose an authorized unit. With multiple results, compare up to four reports from the current page with matching dates, region filter, metric and region dimension. Check the source, revision and saved total or posted count. Empty and failed refreshes are excluded. Selection is temporary and clears when scope or eligibility changes.

For duplicate codes, verify the report ID beside the code in the list and the result.

## Trace a difference to a region

Select exactly two eligible reports under **Compare reports**. Select the reference first. The regional table shows the second report minus the reference, sorted by the absolute size of the difference. **Swap reports** reverses the calculation. With three or four selections the chart stays available and the pairwise table closes.

For example, Muscat moving from 2.001 to 2.000 OMR contributes −0.001 OMR. A Sohar group worth 1.000 OMR present only in the comparison brings the total difference to +0.999 OMR. **No group** means the report has no matching group. Its contribution to the sum is zero, while a reported zero is displayed numerically. Compare the source versions before interpreting differences. The comparison uses the saved groups on the current page and ignores temporary filters on individual report cards.
