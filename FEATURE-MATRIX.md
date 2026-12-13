# Ghayl Insight | مصفوفة ميزات غيل إنسايت

**Target 1.0.0 · In development · 2026-12-13**

An analyst needs a repeatable definition of posted revenue. A manager needs the authorized regional breakdown, active filters and source date behind every total. The first release targets operator-approved local sales extracts in OMR.

يحتاج المحلل إلى تعريف ثابت للإيراد المرحّل، ويحتاج المدير إلى معرفة مصدر الأرقام وفترتها ونطاق الوصول إليها. يحفظ التنفيذ الحالي مجاميع التقرير ويتخلص من الصفوف الأصلية. وقت الاستيراد لا يثبت حداثة المصدر. يشترك مستخدمو المستأجر المخوّلون في السجلات، فلا تستخدمه لبيانات محصورة بوحدة تنظيمية.

## First-party evidence

Sources accessed 2026-12-13. These are maintainers' descriptions across editions. No competitor instance was tested. The last column gives Ghayl design decisions. See the [initial comparison](docs/research/competitors.md) for the original fixture.

| Source | User task and interface | Setup, operation and integration | Decision |
| --- | --- | --- | --- |
| [Metabase query builder](https://www.metabase.com/docs/latest/questions/query-builder/editor) | Analysts choose data, filter, group and preview before visualization. | Administrators [connect databases](https://www.metabase.com/docs/latest/databases/connecting) and manage privileges and metadata syncing. | Offer a guided sequence from approved source to grouped preview. Limit the initial source to validated local extracts so users need no database credentials. |
| [Apache Superset](https://github.com/apache/superset) | Analysts build charts using shared metric and dimension definitions. | SQL engines use suitable Python drivers and SQLAlchemy dialects. A programmatic API supports customization. | Reference versioned definitions in tiles so users cannot accidentally change units or the inclusion rule. Defer connectors and free-form queries. |
| [Redash dashboards](https://redash.io/help/user-guide/dashboards/dashboard-editing/) | Managers combine existing visualizations and text, then apply shared dashboard filters. | Widgets reuse query results. Cached results can have different ages and browser refresh depends on an open dashboard. | Show source version and timestamp for each tile. Track explicit refresh runs and flag mixed versions. |

## Release decisions and verification

Baseline **3631c51**, [rules](src/Modules/Insight/Modules.Insight/Features/v1/Rules.cs), [API](src/Modules/Insight/Modules.Insight/Features/v1/Records.cs), [dashboard](clients/dashboard/src/pages/insight.tsx) and [unit cases](src/Tests/Insight.Tests/RulesTests.cs). Pending means full acceptance lacks verified results in this review. Source status is a static observation. Both P0 and P1 block launch. P2 is deferred. No competitor code or embedded UI is used.

| Feature | Problem | Priority and decision | Implementation target | Acceptance criterion | Baseline and test status |
| --- | --- | --- | --- | --- | --- |
| I01 Source authorization | A tenant can include unrelated departments. | P0 extend | Require an approved dataset in one organization and unit per version. Enforce tenant, organization, unit and user grants before aggregation, lookup, paging and export. Restrict unassigned legacy snapshots. | A cannot see B's 7,000 baisa row, dataset name, totals or counts. Revocation removes saved and cached views. Deny anonymous, root and impersonated writes. | Tenant-wide only. Pending |
| I02 Local ingestion | Malformed extracts distort reports. | P0 extend | Keep five headerless fields in order of date, region, status, currency and whole baisa. Validate all rows before persistence. Keep per-day regional totals and counts for approved source versions. Discard raw rows. | Accept 1,000 rows, 64,000 characters and 50 regions at their respective limits. Reject each limit plus one, bad dates, unknown statuses, decimals, negatives, USD and amounts over one billion. No partial writes. | Paste parser exists. Only result groups stored. Pending |
| I03 Metric catalog | Conflicting definitions change totals. | P0 extend | Register bilingual ID, version, unit, allowed dimensions and typed aggregate. Keep posted-omr-v1 as sum of posted integer baisa. Offer posted row count as a second metric. | Both locales resolve identical IDs. Reject SQL, arbitrary expressions and unknown dimensions. Maximum batch sum is 1,000,000,000,000 baisa. Preserve exact sums and three OMR decimal places. | Fixed revenue and counts only. Pending |
| I04 Period and region | Double counting occurs at month boundaries. | P0 retain and extend | Apply inclusive start and exclusive end using Asia/Muscat calendar dates. Match trimmed regions ordinally. Group on server before rendering bars and a readable table. | June fixture below yields 1.750 OMR. Reject empty or reversed ranges. Show an empty result for no rows and an explicit zero for posted zero. | Domain cases exist. Pending |
| I05 Saved reports | Users cannot reproduce a total after an update. | P0 extend | Save dataset version, source as-of time, import time, metric version, dimension, filters and grouped result. Keep normalized codes, uniqueness and atomic creation. | Two same-code concurrent saves yield one report and one 409. Reopen after source refresh and retain original version, period and total. Unknown source time is labeled unknown. | Snapshot and import time only. Pending |
| I06 Dashboard | Users repeat the same comparison manually. | P1 adopt | Save a layout of reusable revenue and count tiles with notes, shared period and region filters. Apply one authorized version to compatible tiles. | Select Muscat for June and see 1.250 OMR and 2 rows. Reset to 1.750 and 3. Reopen with saved filters. Flag incompatible tiles explicitly. | Snapshot cards only. Pending |
| I07 Sharing | A link can outlive access. | P1 adopt | Authorize the viewer against both report and source on every request. Clear stale state on logout, expiry and identity changes. | A shared link works for a granted reader. Remove source access and revisit in same browser. No preview, counts, cached data or export remain available. | Planned. Pending |
| I08 Refresh history | Import time can conceal stale source data. | P1 adopt | Store source version, actor, timestamps, result and failure reason per refresh. Publish only a complete validated version. | A failed import leaves prior values available with a warning. A successful retry creates one new version. Prior reports remain reproducible. | New code required per save. Pending |
| I09 CSV | Export may expose hidden data or corrupt amounts. | P1 adopt | Reauthorize on download, export only filtered aggregates with version, period, currency and units. Quote fields, neutralize spreadsheet formulas and audit downloads. | Compare CSV totals and counts to I06. Verify Arabic, quoted region names and formula-like text. Deny revoked viewers. No raw rows. | Planned. Pending |
| I10 Connectors, joins and scheduling | New sources and delivery paths can duplicate or disclose data. | P2 defer | Evaluate read-only adapters, reviewed join cardinality and recipient-specific delivery independently. | Require source isolation, reconciliation against a known total and recipient revocation tests before enablement. | Deferred. No test run |

## Reconciliation fixture

Use separate datasets for organizations A and B. For A include June 2026 posted Muscat rows of 1,000 and 250 baisa, a Dhofar posting of 500, a Muscat draft of 9,000 and a July 1 Muscat posting of 400. Put the June 7,000 baisa posting in B only. Query A for June 1 through July 1 exclusive. Muscat contributes 1.250 OMR and Dhofar 0.500. The total is 1.750 across three posted rows. Check the API, table, chart labels, reopened report and CSV against these constants.

Run I01–I09 against PostgreSQL and the live API. Repeat with keyboard navigation at 375, 768 and 1280 px in Arabic RTL and English LTR, both themes. Check currency direction, date order, errors, zero and empty results. Record commit, commands, environment, run IDs and nonzero counts in [test evidence](docs/TEST-EVIDENCE.md). Mocked responses cannot establish persistence or isolation.

[دليل المستخدم](docs/ar/product.md) · [User guide](docs/en/product.md) · [Known limitations](KNOWN-LIMITATIONS.md)

## Initial validation · 2026-12-13

Baseline commit 3631c51f92888528b507ebc4851fd2a0f2889edb

GitHub blocked runner allocation due to account payment or spending limits. No tests ran. Review billing before retrying.

- [Prepare foundation](https://github.com/GhaylStack/ghayl-insight/actions/runs/49101465261) · attempt 1 · failure
- [Product CI](https://github.com/GhaylStack/ghayl-insight/actions/runs/49101465181) · attempt 1 · failure

تعذّر بدء المهام بسبب الفوترة. لم تُنفَّذ اختبارات التطبيق في هذه التشغيلات. راجع [معايير القبول](FEATURE-MATRIX.md) قبل اعتماد الإصدار.

[Independent Windows checks by commit](WINDOWS-VERIFICATION.md) · [Implementation review](https://github.com/GhaylStack/ghayl-insight/pull/2)
