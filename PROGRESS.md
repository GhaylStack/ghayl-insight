# Ghayl Insight · 2026-12-13

[Draft 2](https://github.com/GhaylStack/ghayl-insight/pull/2) targets `build/initial-foundation` at `3631c51`. Only `codex/insight-release` was written. Read [the coordinator’s scope](https://github.com/GhaylStack/ghayl-insight/blob/codex/release-scope/FEATURE-MATRIX.md) separately. The matrix remains on its own branch.

## Delivered for review

- `99831ba` generated 2,995 files with the pinned GhaylStack template, retained attribution and added solution restore before EF metadata lookup. `57cb5bb` fixed MSG0007 by keeping minimal endpoints in module discovery and omitting empty Mediator registrations.
- `c508e1e` and `ff51772` added the dashboard, snapshots, server filters and tests. `98e3b13` corrected the brand. The dashboard follows Arabic RTL and English LTR, honors tenant appearance and uses the local Tajawal bundle.
- `6acd6ad` added the first Insight migration. `21eb234` normalized the EF-generated C# type without changing the migration ID or operations. `7667282` exposed two endpoint convention failures. `729a36d` moved HTTP context handling to a route group filter and restored plain feature handlers. The checker requires generated sources and project selection. Always check each test process exit code as well.
- Operator approval is a single authorized import. Each source belongs to one active unit. The report owner controls sharing. The unit grant and role are rechecked on reads, edits and export. Raw rows are discarded. Daily posted aggregates, notes, metric, period, region, version and event history are retained.

## Resume

Start from the latest branch head. Read [test evidence](docs/TEST-EVIDENCE.md) and [open gates](RELEASE-CHECKLIST.md).

```sh
git fetch origin codex/insight-release
git switch codex/insight-release
git pull --ff-only origin codex/insight-release
python3 scripts/validate-repository.py
python3 .github/scripts/check-product.py
dotnet restore src/GhaylInsight.slnx
dotnet build src/GhaylInsight.slnx -c Release --no-restore -warnaserror
```

Reproduce the clean Docker build with `docker build --target valkey-alpine deploy/docker/maintenance` on a network with working TLS to the Alpine v3.24 indexes. Recheck `bash run-local.sh` and Windows `.\run-local.cmd`. Never skip package verification. Use the live acceptance steps in the handbook.

## نقطة الاستئناف

العمل في مسودة المراجعة رقم ٢. لم يتغيّر الفرع الأساسي أو ملف المصفوفة. ابدأ من آخر التزام بالأوامر أعلاه. اختبر بناء الصور على شبكة تثق بسلسلة شهادات Alpine ثم أعد تجربة التشغيل النظيف في النظامين. راجع أخطاء سياق المستأجر وسجل التدقيق قبل قرار الإطلاق. لا تدمج أو تنشر قبل إغلاق البوابات لدى المنسّق.

## Windows laptop handoff · متابعة على اللابتوب

Open the repository in a local Codex session. Use a fresh directory for the clone if no local checkout exists. Preserve any existing edits. The cloud host cannot access the laptop.

```powershell
git clone --branch codex/insight-release --single-branch https://github.com/GhaylStack/ghayl-insight.git
Set-Location ghayl-insight
$env:PYTHONUTF8 = "1"
dotnet --version
node --version
docker info --format '{{.ServerVersion}}'
python scripts/validate-repository.py
python .github/scripts/check-product.py
dotnet restore src/GhaylInsight.slnx
dotnet build src/GhaylInsight.slnx -c Release --no-restore -warnaserror
dotnet test src/Tests/Architecture.Tests -c Release --no-build
dotnet test src/Tests/Insight.Tests -c Release --no-build
dotnet test src/Tests/Integration.Tests -c Release --no-build --filter "FullyQualifiedName~ProductBoundaryTests"
.\run-local.cmd -CheckOnly
```

ابقَ على فرع التنفيذ نفسه. تحقّق من إصدار SDK ‏11.0.101 وNode ‏26.14.0 ومن تشغيل حاويات Linux. أوقف التسلسل عند الخطأ. بعد نجاح الفحوص شغّل `.\run-local.cmd` في بيئة تطوير معزولة. سجّل نتائج Windows في أدلة الاختبار دون تعديل ملف المصفوفة.

### Final Linux check · آخر فحص

`729a36d` application source passed the Release build with warnings as errors and 77/77 focused backend tests (64 architecture, 10 unit, 3 HTTP). Session and file isolation previously passed 5/5. Resume with the Windows laptop checks above. No connection to the physical laptop was available from the cloud session.

## Windows follow-up · 2026-12-13

After `3c22f42`, readers receive the latest refresh warning without the owner's event history. Sharing changes no longer clear a failed refresh. Region whitespace is normalized once before computing displayed and exported groups. Added unit, HTTP and bilingual mock regression assertions.

تظهر للمشاهد نتيجة آخر تحديث دون سجل المالك، وتتطابق تصفية المنطقة بين التقرير وملف التصدير.


## Windows checkpoint · 4201713

Release build, 11/11 unit, 64/64 architecture, 3/3 product HTTP and 106/106 additional HTTP tests passed. Chromium mocked suite, 14 passed. Connected login passed in both languages. See [test evidence](docs/TEST-EVIDENCE.md). Resume with clean Windows startup, data-preserving recovery, paired off-host recovery and remaining scope scenarios. Keep the draft open.

## Insight candidate · 2026-12-13

- `357607e` introduced independent tenant lookup and cache scopes, shutdown drainage, explicit audit replay, masked payloads, bilingual import failure details and stronger verification. The Release build, 656 unit/architecture cases, 122 selected Docker-backed cases, dashboard production build, 16 mocked browser cases and connected Arabic and English journeys passed.
- `4c3fb41` partitions effective permission cache entries by the user's home tenant. Root operators keep the claim tenant for their own permissions. Mutations evict the resolved tenant's entry. No grant, session or permission rows are rewritten. Retire older binaries together to prevent continued use of the legacy cache namespace.
- `9dcd5c9` changes the integration fixture to prepare the audit table before publishing the first root insert. The API does not own production migrations. The full Release rebuild passed.
- `58d1049` isolated synthetic markers from real catalog events. All 21 focused cases passed, including the cold root override and warm cross-tenant cache denial. The first real root audit event was present exactly once.
- `89fb468` separates the in-session revocation response from the subsequent page reload. Both connected language journeys passed on a fresh stack. SQL showed 1,131 distinct audit IDs and four report exports with no new live fallback file.

Read [acceptance](docs/ACCEPTANCE.md), [test evidence](docs/TEST-EVIDENCE.md), [audit recovery](docs/AUDIT-RECOVERY.md) and [remaining gates](RELEASE-CHECKLIST.md). The original Linux fallback cannot be matched to SQL without its source environment. Preserve any existing local fallback files separately. No merge or publication was performed.

عُزلت ذاكرة الصلاحيات بحسب المستأجر، وأضيف اختبار لإغلاق الخدمة واستعادة أحداث التدقيق بعد إعادة التشغيل. بقيت السجلات القديمة في بيئتها، ولا يجوز نقلها إلى قاعدة اختبار أخرى. راجع أدلة القبول وبوابات الإصدار قبل النشر.

## Paired recovery at d0d3b48

73 tables and 1 private objects matched on the same host. See [rollback impact](docs/TEST-EVIDENCE.md). Next verify independent-host recovery and hosted checks at the final commit.

## Primary button accessibility · 271fc93

Rebuilt both clients after the contrast correction. The focused 40-state Chromium check passed. [Evidence](docs/TEST-EVIDENCE.md)
