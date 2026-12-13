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
