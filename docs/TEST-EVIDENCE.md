# Ghayl Insight verification record

[Actions](https://github.com/GhaylStack/ghayl-insight/actions) · [English procedure](en/testing.md) · [إجراءات التحقق](ar/testing.md)

This file lists the evidence required for a candidate commit. No CI outcome is asserted here. Check the run for that exact commit and record failed or skipped jobs separately.

لا يثبت وجود أوامر الاختبار نجاحها. طابق معرّف النسخة مع تشغيل GitHub Actions وأرفق النتائج الفعلية وسجّل أي إخفاق أو تخطٍّ.

| Check | Evidence to retain |
| --- | --- |
| Foundation | Pinned commit `8de49efb83121816f5842628946ce6a6096fc94b`, prepared solution and reviewed `InitialInsight` migration |
| Domain | Release build, architecture report and `Insight.Tests` results |
| Persistence | Docker-backed integration report with `FullyQualifiedName~ProductBoundaryTests` and tenant isolation results |
| Browser | Chromium report and screenshots for `tests/insight/records.spec.ts`. HTTP is mocked. |
| Deployment | PostgreSQL upgrade, restart, second migration and backup restoration with synthetic records |

## Live acceptance

Use the three rows in the user guide. Confirm the draft is excluded and posted revenue totals OMR 1.750.

استخدم الصفوف الثلاثة في دليل الاستخدام وتحقّق من استبعاد المسودة وأن مجموع الإيرادات المرحّلة 1.750 ريال عُماني.

```sh
dotnet build src/GhaylInsight.slnx -c Release -warnaserror
dotnet test src/Tests/Insight.Tests/Insight.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~ProductBoundaryTests"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/insight/records.spec.ts
```

## Local evidence · 2026-12-13

Linux cloud, .NET SDK 11.0.101, Node 26.14.0, Docker 29.9.2, PostgreSQL 18.7 Alpine and RustFS 1.0.7. Results below describe specific working trees. The final commit includes documentation. No hosted success or Windows runtime success is inferred.

| Command or exercise | Observed result |
| --- | --- |
| `python3 scripts/bootstrap-foundation.py ../starter` then `python3 scripts/integrate-product.py` | GhaylStack 8de49efb83121816f5842628946ce6a6096fc94b, template 1.1.0, 2,995 files copied. Existing overlays retained. |
| `python3 scripts/prepare-migrations.py` and `python3 .github/scripts/check-product.py` | InitialInsight 20261213113736 and snapshot. Added solution restore for clean EF metadata, removed invalid Mediator generator entries, normalized the class name for CA1707 and S101. Repeated generation skipped. |
| `dotnet build src/GhaylInsight.slnx -c Release --no-restore -warnaserror` | 65 projects built, zero warnings or errors with the migration naming correction in 21eb234. Rebuild with 7667282 endpoint naming also compiled. |
| Release tests above using `--no-build` | 21eb234 source, 10/10 Insight cases and 3/3 ProductBoundaryTests with real Testcontainers HTTP fixture. Cross-tenant and cross-unit denial, owner-only history, revocation, invalid import, concurrent create and refresh, stale CSV. Architecture 63/64 due to feature dependency on HttpContext. The intermediate rename at 7667282 caused two endpoint convention failures (62/64). The group filter correction is in 729a36d. |
| `dotnet test src/Tests/Integration.Tests -c Release --no-build --filter "FullyQualifiedName~SessionTenantIsolationTests\|FullyQualifiedName~FileTenantIsolationTests"` | 5/5 passed on the first successful build. |
| `dotnet package list --project src/GhaylInsight.slnx --vulnerable --include-transitive --no-restore` | All 65 projects reported no known vulnerable packages from the configured sources. Resolved Finbuckle.MultiTenant 10.2.0. |
| `npm audit` at root and with `--prefix clients/admin` and `--prefix clients/dashboard` | 0 known advisories in each audit. |
| `npm ci`, `npm run build` and `npm run lint` in each web client | Both production builds succeeded. ESLint zero errors, 8 admin and 12 dashboard warnings. |
| `npm run test:e2e -- --project=chromium tests/insight/records.spec.ts --workers=1` in clients/dashboard | 14/14 against Vite preview of built client, mocked HTTP. English/Arabic, light/dark, 375/768/1280 px, keyboard filtering and revocation on reload. Earlier Vite development runs under build contention timed out on reload (13/14 and 12/14). No test timeout changed. |
| `npm ci --ignore-scripts --no-audit --no-fund`, `node scripts/build-docs.mjs`, `git diff --exit-code -- site` | Clean Linux clone at 21eb234, 18 articles, bilingual search, no site drift. Recovery and live-test instructions subsequently added and rendered. |

### Live checks

- Ran the Release DbMigrator with `apply --seed`, `apply`, and `list-pending` on a disposable database. Both applies succeeded. The catalog reported zero pending. The module initializer applied Insight only on the first run. A sample indexed tenant/unit list query over 10,000 synthetic records returned 21 rows in 0.816 ms with EXPLAIN ANALYZE. This measures SQL alone.
- Ran `pg_dump -Fc` and `pg_restore --exit-on-error` to a distinct empty database. Compared 10,000 rows and a deterministic digest of ordered IDs and codes. These matched. This was a schema and synthetic record rehearsal, not a full business recovery drill.
- Ran the Release API directly with local PostgreSQL and Valkey. Both `/health/live` and `/health/ready` returned 200, 16 registered checks healthy. Chromium against the built dashboard saved and reopened June reports in both languages and verified Muscat CSV (2 rows, 1,250 baisa). The API confirmed 1,750 baisa per full report. Two save and two export events were found. First run p95 501.8 ms over 30 sequential GETs. The repeat with `node scripts/verify-insight-live.cjs` and 7667282 handlers passed both languages, p95 1,787.8 ms during compilation. No load acceptance asserted.
- Initial live logs showed disposed TenantDbContext queries and a single tenant entity-change audit fallback entry. The second run showed no disposed-context exception. Cause not established. Review audit persistence separately before launch. The fallback and local configuration are ignored by Git.
- Clean `bash run-local.sh` started Aspire but PostgreSQL, RustFS and Valkey images failed to build. `docker build --target valkey-alpine deploy/docker/maintenance` reproduced Alpine v3.24 index TLS failures and exit 99. No checks were disabled. Direct API and Testcontainers runs used isolated services.
- [Independent Windows record](https://github.com/GhaylStack/ghayl-insight/blob/a7a278a/WINDOWS-VERIFICATION.md) recorded 10/10 unit tests at 6acd6ad and HTTP compilation blocked by CA1707/S101 before 21eb234. Repeat on the current head. [Prepare](https://github.com/GhaylStack/ghayl-insight/actions/runs/49101465261) and [CI](https://github.com/GhaylStack/ghayl-insight/actions/runs/49101465181) failed before hosted validation. The coordinator confirmed billing blocked runner allocation.

## ملخص التحقق

نجح بناء الحل والواجهتين واختبارات الوحدة العشرة واختبارات HTTP الثلاثة وخمسة اختبارات لعزل الملفات والجلسات على النسخ المذكورة. نجحت ١٤ حالة متصفح بمحاكاة HTTP على نسخة الإنتاج، ونجح الحفظ وإعادة الفتح والتصفية والتصدير باللغتين مع الخادم الفعلي. استُعيدت عشرة آلاف سجل تجريبي وتطابقت البصمة. بقي تشغيل Aspire الكامل ومراجعة التدقيق وإعادة فحوص Windows وActions على النسخة النهائية. لا تعني النتائج المحلية موافقة على النشر.

## Final backend rerun before laptop handoff

The source correction in `729a36d` removed HttpContext from the report handlers. The same application sources are present at `2aa0b19`. The full Release build using the command above succeeded with 65 projects, 0 warnings and 0 errors. The three focused Release test processes with `--no-build` produced 64/64 architecture, 10/10 Insight and 3/3 ProductBoundaryTests, with 0 failures and 0 skips. `python3 .github/scripts/check-product.py --results` verified the TRX selections. The earlier browser and session/file runs were separate. Full clean startup, hosted gates and audit review are still open.

نجح البناء بعد فصل سياق HTTP عن معالجات التقارير، ونجحت ٦٤ حالة معمارية وعشر حالات وحدة وثلاث حالات HTTP بلا إخفاق أو تخطٍّ. بقيت بوابات التشغيل النظيف والتحقق المستضاف ومراجعة التدقيق.

## Windows follow-up · 2026-12-13

With Python UTF-8 mode, `python scripts/validate-repository.py`, `python .github/scripts/check-product.py` and `git diff --check` passed on the implementation changes.

After `3c22f42`, readers receive the latest refresh warning without the owner's event history. Sharing changes no longer clear a failed refresh. Region whitespace is normalized once before computing displayed and exported groups. Added unit, HTTP and bilingual mock regression assertions.

تظهر للمشاهد نتيجة آخر تحديث دون سجل المالك، وتتطابق تصفية المنطقة بين التقرير وملف التصدير.

Recheck I04, I07, I08 and I09 with Insight.Tests, ProductBoundaryTests and tests/insight/records.spec.ts on this candidate. Confirm owner-only history, reader warnings across sharing, and identical trimmed region totals on screen and in CSV.

After `00b5127`, both validation scripts specify UTF-8 explicitly for product metadata, documentation, provenance and the solution. Both commands passed on Windows without setting PYTHONUTF8.


## Windows laptop verification · 4201713

Existing Windows 11 Pro, SDK 11.0.101, Docker Linux 29.10.1, PostgreSQL 18.7, RustFS 1.0.7, Node 26.13.1, Playwright 1.65.2. Tested source **4201713**. A repeat launcher preflight passed once the shared Aspire ports were available.

- Source and test selection passed with Python 3.13.16 using the default Windows encoding environment. Release solution build passed with -warnaserror. Insight.Tests 11/11, Architecture.Tests 64/64, HTTP filter FullyQualifiedName~ProductBoundaryTests 3/3. Separate session, file, health and organization HTTP filter 106/106. Counts are passed/total.
- Both web clients built. npm audit reported zero known vulnerabilities per client. The transitive NuGet scan returned no vulnerable packages across 65 projects.
- Chromium, one worker, tests/insight/records.spec.ts with mocked routes, 14 passed. The original long Windows PATH prevented command resolution. Retried with a process-local PATH and an isolated Vite port. Mocked SignalR warnings do not establish a live connection.
- Separate disposable services used random loopback ports. DbMigrator apply passed twice. pg_dump and pg_restore into another database on the same instance produced identical sorted schema/table inventories (61 tables). This checks the inventory only.
- A separate seeded run reached /health/ready HTTP 200. Chromium signed in with two independent Acme tenant administrator sessions at 360 px Arabic RTL and 1440 px English LTR, read the authenticated profile and opened /insight without horizontal overflow. On a separate empty PostgreSQL fixture, EF generated the reverse SQL and psql executed it with ON_ERROR_STOP. DbMigrator then restored the original schema, table, column name, type and nullability inventory. Result: reversed 20261213113736_InitialInsight to 0 reapplied 656 columns. No operational data was downgraded. The product live script passed with endpoints mapped to the isolated stack.

Reproduce from the solution root using the project and filters in product.json. Use dotnet build src/GhaylInsight.slnx -c Release -warnaserror -m:2, dotnet test for each project with -c Release --no-build and the indicated filters, npm run build per client and the Chromium product spec with --workers=1. The live probe ran the Release API and Vite directly with test-only PostgreSQL, Valkey, RustFS and Mailpit. No stock Aspire startup, clean OS install, production data rollback, off-host object recovery or final CI pass is inferred.

## Candidate checks

Windows 11 Pro, .NET 11.0.101, Node 26.13.1, Chromium 159.0.8154.6, Docker Linux with PostgreSQL 18.7 and RustFS 1.0.7. All data was synthetic. Local run IDs use the Muscat date, commit and stage. [Acceptance criteria](ACCEPTANCE.md) and [recovery steps](AUDIT-RECOVERY.md).

### 20261213-357607e

Release application source `357607ee506739e34cba6a97bdb690b63eeb9406`. No migrations changed. The initial build flagged analyzer errors involving synchronous file access, logging and tests. After correction the complete solution compiled with zero warnings and zero errors. The dashboard production build succeeded. The initial mocked suite passed 14 cases. Adding two unsupported-definition cases brought the rerun to **16/16**. These browser routes mock transport and log failed realtime negotiation.

| Release test project | Passed / total |
| --- | --- |
| Insight.Tests | 12/12 |
| Auditing.Tests | 70/70 |
| Identity.Tests | 405/405 |
| Multitenancy.Tests | 105/105 |
| Architecture.Tests | 64/64 |
| Integration.Tests, selected | 122/122 |

The integration TRX contained 10 Insight cases, 49 auditing, 29 impersonation, 18 session, 12 multitenancy and 4 eventing. No skips. Product HTTP checks covered revoked unit scope, foreign tenant and unit, owner and reader, anonymous, root, impersonated and missing grants. The scoped CSV audit assertion counted two exports by the expected owner. After the failed import, concurrent retry produced one new revision and one conflict. The aggregate and version checks included 10¹² baisa, 50 groups, posted zero, empty result and a historical snapshot. Malformed source, unknown fields, unapproved dimensions and expressions wrote no report.

The separate live run used a disposable stack with Valkey and Mailpit, local HTTPS API on 16712, Vite on 16713, test-only credentials from the environment and real authenticated requests. DbMigrator apply with seed and demo provisioning yielded **598 distinct SQL audit rows**, 13 from the tenant catalog. Both English and Arabic completed save, reload, filter, download, failed refresh, retry, owner history, historical download suppression, zero, empty, sharing, denied reader writes, denied reader history, grant withdrawal, denied download and same-session reload. The reader checked Tab focus and page width at 375, 768 and 1280 px in both themes per language. The full owner journey used 1280 px English and 375 px Arabic. Assistive technology certification remains open.

The table and CSV showed Muscat 1.250 OMR across 2 posted rows. Reset showed 1.750 and 3. The other unit’s 7,000 baisa and the draft and July boundary rows stayed excluded. The live SQL snapshot counted 1,136 events and 1,136 distinct IDs, including 33 catalog and 18 Insight changes. The transactional report log showed four exports, two failed validations, two saves, two shares and two refreshes. Neither live host produced a fallback file. Thirty sequential list requests had a sample p95 of 275.9 ms under shared-machine contention. This is not a capacity estimate. The disposable SMTP service lacked STARTTLS. Mail delivery was not accepted.

### Failure analysis and regression coverage

- The theme cache passed a request-owned TenantDbContext to shared factories. A deferred factory was released only after the request scope had been disposed. Both tenant and default fills now own their database scope. Two other paths abandoned a non-cancellable tenant lookup on cancellation. Session and event lookups now settle before disposing the scope.
- The original worker skipped its final drain on cancellation, cleared an interrupted batch and left both queues unread. DbMigrator deliberately removes background workers, so it now explicitly drains provisioning events at shutdown. A nine-event mixed-lane test interrupts the first write after SQL commit and verifies all nine IDs once. An independent worker test exhausts three attempts, stages the two-event fallback with one ID already committed, restarts a new worker, then verifies both IDs, metadata and JSON payload. Corrupt input stays pending. Conflicting duplicates and failed fallback writes throw. Missing tenants are never silently acknowledged. These tests cover graceful stop and worker restart. Forced termination remains outside this guarantee.
- A separate integration fixture started the worker before creating the audit schema. Its initial root insert produced one new JSONL event at 18:07:10 despite a green test suite. The same ignored file already held 346 records from earlier test databases. Those records were preserved and never imported into another deployment. The historical Linux event and complete call stack are unavailable. These results identify reproducible defects without attributing a specific historical event to an unobserved cause.
- Report codes, snapshot data and payloads stay masked in entity audit diffs. HTTP auditing omits request and response bodies for this route. Export events remain transactional in the report schema.

### Reproduction

Use a clean checkout with restored dependencies. Run these commands in PowerShell from the product root.

```powershell
dotnet restore src/GhaylInsight.slnx
dotnet build src/GhaylInsight.slnx -c Release --no-restore -warnaserror -m:2
foreach ($name in 'Insight.Tests','Auditing.Tests','Identity.Tests','Multitenancy.Tests','Architecture.Tests') {
    dotnet test "src/Tests/$name/$name.csproj" -c Release --no-build --logger trx
    if ($LASTEXITCODE) { throw $name }
}
dotnet test src/Tests/Integration.Tests -c Release --no-build --logger trx --filter "FullyQualifiedName~ProductBoundaryTests|FullyQualifiedName~AuditLifecycleTests|FullyQualifiedName~TenantThemeTests|FullyQualifiedName~ImpersonationTests|FullyQualifiedName~Sessions|FullyQualifiedName~Auditing|FullyQualifiedName~DedicatedTenantRoutingTests"
npm run build --prefix clients/dashboard
Set-Location clients/dashboard
node node_modules/@playwright/test/cli.js test tests/insight/records.spec.ts --project=chromium --workers=1
```

For the live run use [the disposable development harness](../scripts/verify-insight-live.cjs) per [cycle 2](QA-CYCLE-2.md). Map its loopback origins to the isolated API and dashboard. Use one API database per run and inspect the two hosts’ private fallback directories. Count audit IDs in the test database before and after the journeys. The direct API and Vite launch does not certify a fresh Windows installation or hosted CI.

### 20261213-9dcd5c9

Commit `4c3fb411ffa3096c58b456d940af141397493258` changes the effective permission cache key. It includes a length-delimited tenant ID and the checked user ID. The root caller's own permissions are cached under their claim tenant even when targeting another tenant by header. A role or group mutation invalidates the entry in the resolved tenant. Retire instances reading the old user-only key during rollout. No database migration or grant backfill is required.

Commit `9dcd5c97757510de468b96a712acb686c9dc3a3a` prepares the disposable fixture's audit schema before publishing the first root catalog change. A separate attempt to compile the test project to an alternate output with dependencies disabled could not locate a referenced DLL. The regular solution build succeeded on all 65 projects with zero warnings and zero errors. The first focused run passed 20/21, including all 8 tenant-header and 2 group-role checks. The new root assertion also encountered unrelated synthetic events with the same source tag. These contained no entity table field. The follow-up distinguishes the synthetic markers and requires exactly one insert for the actual root catalog key.

### 20261213-58d1049

Commit `58d1049b000a365cff833ef4bed9c6cdc20647e6` changed only the lifecycle test after the full solution build. The targeted Release rebuild succeeded with zero warnings and errors. Scoped ESLint on the two dashboard sources and the browser spec passed.

```powershell
dotnet build src/Tests/Integration.Tests -c Release --no-restore --no-dependencies -m:1 -warnaserror
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~ProductBoundaryTests|FullyQualifiedName~AuditLifecycleTests|FullyQualifiedName~TenantHeaderOverrideTests|FullyQualifiedName~GroupRolePermissionTests" --logger trx
```

Passed **21/21** with no skips. The four report boundaries, seven audit lifecycle cases, eight tenant-header cases and two group-role cases overlap the earlier run. The test checked an authorized warm cache for tenant A and rejected the same ID missing in tenant B. A cold root cache resolved the caller's own permissions while the header targeted another tenant. A group-only role granted access through both the permissions list and endpoint gate. The real root insert persisted exactly once. The pre-existing fixture fallback remained at 492,718 bytes with unchanged modification time across both runs after the migration-order correction.

### 20261213-58d1049-live-2

The first live follow-up returned a nonzero Node exit after the expected reader denials. Its sanitized output did not identify the failing assertion. Review found that a pending authorization refresh could satisfy the reload listener. The rerun used the application at `58d1049` and the browser harness at `89fb46870fa95ad161d3efe91f4af55292894b81`. The local runner records the application SHA at startup and reads the script after the separate login probe. The revised script asserts an empty list response after denial **before** registering a fresh listener for reload.

Both connected language journeys and all 12 reader layout samples passed. The new database again had 598 distinct audit IDs after provisioning, 13 from the tenant catalog. After both journeys the SQL snapshot contained **1,131 rows and 1,131 distinct IDs**, 33 catalog events and 18 Insight changes. Transactional actions comprised four exports, two invalid-row attempts, two refreshes, two saves and two shares. No live fallback file was present and captured startup diagnostics contained no disposed-context exception. The local SMTP limitation and canceled-request diagnostics remain. Thirty sequential reads had a sample p95 of 347.8 ms. This run used disposable infrastructure. Shutdown and replay evidence comes from the controlled worker tests above.

## Populated recovery rehearsal · d0d3b48

Used isolated Windows Release binaries, PostgreSQL 18.7, Valkey and RustFS with synthetic data. Signed in, finalized a private file, checked its downloaded SHA-256 and denied metadata and download to another tenant. Stopped the writer, captured the database with pg_dump -Fc and read the object inventory. Restored the dump to a populated rehearsal copy before executing reverse SQL only on that copy. The reverse migration from 20261213113736_InitialInsight to 0 changed or removed insight.Records, insight.ReportEvents.

Used pg_restore --exit-on-error with a fresh empty target and a separate object store. Compared deterministic row SHA-256 values for all 73 application and infrastructure tables, 2178 rows including 1200 audit entries. Manifest SHA-256 was 1ecf5c7afd9676f6f6ff6dd2c9eb9530b9dfdd082a965a38df3131c6e98e6f63. All 1 object digests matched. Reapplied migrations and restarted with fresh Valkey. Owner read and digest passed again, both cross-tenant access attempts were denied. Stopping the restored database yielded 503 on readiness and 200 on liveness. The source snapshot was unchanged.

For rollback, suspend writes and jobs. Preserve the failed state and reconcile subsequent writes before reopening. Restore the matching binaries, databases and object versions to a fresh environment and compare row digests, audit history and permission checks. Do not run destructive reverse SQL on operational data. An independent recovery host is still required.

## Button contrast and focus at 271fc93

The default button inherited bright preset fills and a translucent focus ring. The shared component now limits background lightness and chroma while retaining the hue, uses white text and offsets the solid foreground outline by 3 px. This includes the admin signal alias.

Both clients built with npm run build. Both lint processes exited 0. The existing Fast Refresh warnings remain (dashboard 12, admin 8). With production CSS and classes read from the actual Button component, a Chromium keyboard fixture used Tab and checked focus-visible with a solid 3 px outline and 3 px gap on a card. Covered 6 dashboard accents in both themes and 7 admin accents in both themes for the default and signal variants. All 40 states passed. Minimum computed text contrast 5.78 to 1, modeled at 1.05 hover brightness 5.35 to 1 and focus outline against card 15.67 to 1. This focused fixture complements connected browser evidence. It does not certify every screen, custom palette or assistive technology.

## Owner revision comparison · 2026-12-14

The [competitor study](research/competitors.md) identifies guided filters, shared definitions and reusable report views as priorities. Owners can select a historical snapshot and choose **Compare with current version** (مقارنة بالإصدار الحالي). The dashboard requests the current revision using the historical date bounds and region through the existing authenticated read endpoint. It checks definition and filter compatibility before calculating signed changes in integer baisa and posted rows. Regions are ranked by absolute revenue change, including newly present and missing regions. No API, permission or persistence changes.

The dashboard production build and scoped ESLint passed. Chromium ran the complete dashboard product spec against Vite preview at localhost port 19272 with one worker and mocked HTTP routes. All 18 tests passed. First attempts hit the sandbox browser path and a Vite server lock. The successful run used installed Chromium 159 and the freshly built dashboard.

The two new cases used English light at 1280 px and Arabic dark at 375 px. The fixture changed from OMR 1.750 and three rows to OMR 1.550 and four. Assertions covered the net decrease of 200 baisa, the additional row, the regional breakdown, explicit filter parameters, a mismatched metric and removal of the report after a 404. Reader cases checked absence of the owner controls. Both comparison screenshots were inspected. The live Docker-backed API suite was outside this dashboard-only run.

## 2026-12-14 · Read-only sales feed, reviewed region join and private schedules

Runtime and dashboard source `c63ed6cfa69b4479e574209d11b988a8751885c2`. Windows, .NET SDK 11.0.101, Release, two logical processors. Incremental builds reused the existing restored dependency graph. Test-only follow-up changes use asynchronous fixture I/O and correct the HTTP test request initializer.

- Insight and Organizations contracts and runtime modules built with zero warnings or errors. No database schema change. Both the API and DbMigrator publishes and their four rebuilt module assemblies carry product version `1.1.0+c63ed6cfa69b4479e574209d11b988a8751885c2`.
- `dotnet test src/Tests/Insight.Tests/Insight.Tests.csproj -c Release --no-restore -m:2 -p:BuildProjectReferences=false` passed 19/19. Tests exercise real temporary feed files, wrong tenant and unit, rejected overrides, duplicate and missing keys, many-to-one conservation, input binding, two retry delays, terminal failures and recovery.
- Dashboard TypeScript project build, Vite production build and targeted ESLint passed. Playwright Chromium on port 19340 passed 20/20 in `tests/insight/records.spec.ts` with simulated HTTP responses. English and Arabic cases verified an explicit review step and that changing the period discards stale approval. Browser tests did not connect to a production feed.
- `node scripts/build-docs.mjs` regenerated 18 bilingual handbook articles. Both search indexes contain `Insight__FeedDirectory`. The [operator procedure](en/product.md) and [الدليل العربي](ar/product.md) include a reproducible sample and recovery steps.
- Local logs under `review-packages/extension/publish/insight` beside this checkout include `verified-unit.log`, `browser.log`, `vite.log`, per-project Release logs and the incremental PowerShell recipe `verify.ps1`. These are local trial artifacts. No external recipients or delivery channels were exercised.

The test-only commit was `c7bca7b8021a91dbd6f8c777a84cfc6e3f78e743`. The Release integration command below passed 5/5 against isolated Testcontainers PostgreSQL 18.7 and RustFS. See `http.log`. The HTTP test configured a temporary unit feed, rejected approval after changing the mapping, accepted the reviewed pair, and rejected replay of that create request. It invoked the real worker with a future due time twice, checked the report advanced once from 1,250 to 2,000 baisa, then changed the mapping and observed scheduling stop. This exercises the persisted scan and authorization path directly. The test did not wait an hour for the timer or restart the service between runs. No hosted CI result is claimed.

```sh
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-restore -m:2 -p:BuildProjectReferences=false --filter "FullyQualifiedName~ProductBoundaryTests"
```

## 2026-12-14 · Scoped writes, queued revocation and mapping failures

Runtime `6db2534f1fb5977935d1946939b3208b1a75145d` and final test fixture `d62af743499f921b1d700d5b9d45897817a09ed0` on top of `067cd76`. Targeted Windows .NET Release builds used two logical processors and reused restored dependencies. The corrected API and DbMigrator were staged separately under `review-packages/extension/publish/insight-next`. Each host and its Insight module DLL reported `1.1.0+6db2534f1fb5977935d1946939b3208b1a75145d`. No running trial was replaced.

- Insight module built with zero warnings and errors. The Release Insight.Tests command above passed 23/23. Duplicate or missing keys, malformed labels and a previously unseen sales key all triggered review immediately while retaining the approved fingerprint and totals. A temporarily unreadable feed keeps bounded retries.
- Release Integration.Tests with the ProductBoundaryTests filter above passed 6/6, zero skips. The isolated PostgreSQL test held the same tenant transaction lock as the organization writer. It observed a pending Manage revocation, then both a pending manual save and scheduled run via pg_locks. After releasing the queue, the save returned 403 and the worker paused with a denied status, retaining 1,250 baisa despite a 9,000-baisa replacement.
- Two concurrent scans and an immediate replay committed one update. A replacement lookup with two entries for the same key paused on its first scan. The test invoked the worker with controlled due times. It did not wait for the wall-clock timer. There were no UI or database schema changes.
- Local evidence files in the staging directory are `module.log`, `unit.log`, `Api.log`, `DbMigrator.log` and `http.log`.
