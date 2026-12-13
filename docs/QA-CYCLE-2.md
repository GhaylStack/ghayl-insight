# Insight QA cycle 2 · 2026-12-13

[Scope PR #1](https://github.com/GhaylStack/ghayl-insight/pull/1) at `0332e8d598569cb86894674571e933e8cba4beec` was read only. [Draft PR #2](https://github.com/GhaylStack/ghayl-insight/pull/2) targets `build/initial-foundation`. The backend was built at `00b5127daf05e6ac69e65cd8333245abc39106e8`. The Windows validation update `2f802cba9e12761315e36915cf169f611fa3c3a0` changed scripts and evidence only. Tested dashboard, browser tests and live harness are committed at `be6c3128101b86ca8401e3c517df41b66a47f6d5`. Insight DLL SHA-256 was `f5dab059a4709c937fb5d1887569e2eba57e5f695cbd555efa6de356df3b0870` in the module, host and all three test outputs.

## القرار والنتائج

نجح اختبار المالك والقارئ في متصفح حقيقي بالعربية والإنجليزية. قبل الإصلاح رفض الخادم التصدير بعد سحب الصلاحية وبقي عنوان التقرير واسم الوحدة ظاهرين. تمسح الواجهة الآن القائمة عند رفض طلب القراءة أو التصدير وتعيد تحميل التقارير المصرح بها. لا يصل إشعار فوري بالسحب إلى صفحة خاملة. تُحدَّث القائمة دوريًا كل دقيقة في الصفحة النشطة.

تطابق مجموع يونيو البالغ ١٫٧٥٠ ر.ع. لثلاثة قيود مع المصدر. بعد تصفية مسقط ظهر ١٫٢٥٠ ر.ع. لقيدين وتطابق ملف التصدير. نجحت اختبارات الخادم الـ٧٨ وحالات المتصفح المحاكية الـ١٤ وطلبات الحمل المختلطة الـ٤٨. تطابقت بيانات التقارير والأحداث والمنح بعد الاستعادة. لا يمثل ذلك تصريح إطلاق. ما زالت متابعة خطأ سياق المستأجر والبريد المحلي وبيئة التشغيل الكاملة والتحقق على Windows وبوابات الإصدار مطلوبة.

## Live I04, I06, I07 and I09 checks

Linux, .NET SDK 11.0.101, Node 26.14.0, Chromium 159.0.8154.6, PostgreSQL 18.7 and Valkey 9.2.1. Direct Release API readiness returned 200. Built SPA with demo mode off. HTTP responses came from the API. Browser requests to external origins were blocked.

- Before the fix the reader's export returned 404 after revocation, but the report article survived the five-second assertion. The UI now resets scoped list queries on detail or export denial (401, 403, 404), clearing metadata before reauthorization. Passive clients still depend on a fresh request or the active page's 60-second poll.
- After the fix both en-US desktop (1280 px) and ar-OM mobile (375 px) passed with separate owner and reader sessions. Owner saved and reopened a June report in each language. The draft and July boundary were excluded. Reader saw no private record with a unit grant alone. Sharing exposed the current report without owner history or edit controls. Reader writes returned 403 and the previous revision returned 404.
- Both tile values matched the localized 1.750 OMR and 3 postings. Filtering padded Muscat returned 1.250 OMR and 2 postings. CSV contained 1250 baisa and the dataset version, excluding Dhofar. Reset restored the original values. Revoking the grant left an empty API list, 404 detail and CSV, zero new browser downloads, and no report before or after reload in the same session. Identity setup, sharing and revocation used authenticated HTTP. Login, owner creation of reports, filters, reset and downloads used Chromium.
- The browser exercise covers the paired tiles and transient filters. It does not certify arbitrary dashboard layouts or persistence of a reader's temporary filter.

## Reproduction and observed results

Reuse the restored dependencies, prior full build and migration procedure in [TEST-EVIDENCE.md](TEST-EVIDENCE.md). Five targeted Release builds had zero warnings and errors. Unit 11/11, architecture 64/64 and Docker-backed HTTP 3/3 passed, zero skipped. Both Python validators passed. Dashboard production build and scoped ESLint passed. Using Vite preview at localhost port 5174, the separate mocked suite passed 14/14 in 42.9 seconds including 12 combinations of direction, theme and width with denied export before reload.

```bash
for p in Modules/Insight/Modules.Insight Host/GhaylInsight.Api Tests/Insight.Tests Tests/Integration.Tests Tests/Architecture.Tests
do
  dotnet build src/$p -c Release --no-restore --no-dependencies -warnaserror
done
for p in Insight.Tests Architecture.Tests Integration.Tests
do
  filter=()
  if [ "$p" = Integration.Tests ]; then filter=(--filter FullyQualifiedName~ProductBoundaryTests); fi
  dotnet test src/Tests/$p/$p.csproj -c Release --no-build "${filter[@]}" --results-directory "$PWD/TestResults" --logger "trx;LogFileName=$p.trx"
done
python3 .github/scripts/check-product.py --results
python3 scripts/validate-repository.py
cd clients/dashboard
npm run build
npm exec --offline -- eslint src/pages/insight.tsx tests/insight/records.spec.ts
# With Vite preview already running on localhost port 5174
npm run test:e2e -- --project=chromium tests/insight/records.spec.ts --workers=1
```

For the live run use a disposable seeded instance only. Serve the built SPA with history fallback at http://localhost:5174 and override the served config.json with `apiBase` set to http://127.0.0.1:5030 and `demoMode` false. Supply INSIGHT_TEST_ROOT_PASSWORD privately in the environment. Run from the repository root.

```bash
INSIGHT_DISPOSABLE=yes INSIGHT_LOAD=yes node scripts/verify-insight-live.cjs
```

Thirty sequential two-report list requests had p95 153.2 ms. The harness added 18 private reports with 1,000 rows each, 50 regions and 1 billion baisa per posting. Four concurrent workers completed 48 checked requests with zero failures. Twelve each exercised full 20-report lists, filtered details, filtered CSV and revoked reader lists. Each large report totaled 1 trillion baisa. Area0 totaled 20 billion across 20 rows. Client p50/p95/max were 84.4/613.0/697.5 ms at 24.13 requests/s. Local short-run timings include response parsing and assertions. Capacity and sustained performance remain unverified.

## Recovery and remaining checks

After requesting API shutdown, ran the following inside the local database environment using a fresh restore database and a private dump. Compare both databases with the same SQL for each table, substituting its qualified name for insight."Records".

```sh
pg_dump -U postgres -d insightqa -Fc > cycle2.dump
createdb -U postgres qa2restore
pg_restore -U postgres -d qa2restore --exit-on-error < cycle2.dump
```

```sql
SELECT count(*), encode(sha256(convert_to(string_agg(row_to_json(t)::text,
  chr(10) ORDER BY t."Id"), 'UTF8')), 'hex') FROM insight."Records" t;
```

| Table | Rows including earlier fixtures | Matching SHA-256 |
| --- | ---: | --- |
| insight.Records | 10025 | 580800a6fed09b23185bb950236a2f32f562a02f7068dd41f75946bc14dc0336 |
| insight.ReportEvents | 50 | 7f99fba6a8283b242dc754c0ab5304e1a950171305faa5062408a9e570a2b052 |
| organizations.Grants | 3 | 968b36b72a3207a87cb7b10baf888d75a8c7ab191c9b277bb13c8adfa442ab41 |

This verifies logical recovery of these tables in the same cluster. Application failover was outside the check. Investigate one TenantDbContext ObjectDisposedException during query enumeration in the API log. No tested request failed unexpectedly during the passing run. Local SMTP refused delivery. The tenant administrator confirmed the synthetic reader via API. Recheck with a local mail sink and trace the context lifetime on the next integrated run. Reuse prior migration, session, file and dependency evidence with its original limitations. Full Aspire validation remains pending after the Alpine TLS failure. Windows and hosted release gates remain with the coordinator. No release approval implied.
