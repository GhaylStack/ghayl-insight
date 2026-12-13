# Ghayl Insight · Windows verification

2026-12-13 · Windows, .NET SDK 11.0.101, Python 3.13.16, Docker Engine 29.10.1. Independent checkouts from the private implementation branch. Each result below applies only to its linked revision.

تخص النتائج الالتزام المحدد في كل قسم. لا تثبت هذه الفحوص نجاح GitHub Actions أو اكتمال متطلبات الإصدار.

## Commands

Run from a clean repository root with Python UTF-8 mode enabled. The HTTP step requires the source gate and a successful unit suite.

```powershell
$env:PYTHONUTF8=1
$env:DOTNET_PROCESSOR_COUNT=4
python scripts/validate-repository.py
python .github/scripts/check-product.py
dotnet test src/Tests/Insight.Tests/Insight.Tests.csproj -c Release --logger 'trx;LogFileName=unit.trx'
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter 'FullyQualifiedName~ProductBoundaryTests' --blame-hang-timeout 8min --blame-hang-dump-type none --logger 'trx;LogFileName=http.trx'
```

## [ff517720bed1](https://github.com/GhaylStack/ghayl-insight/commit/ff517720bed1b61eab551b0c43e6eda8d9eb2221)

Bilingual documentation, product metadata, XML and source provenance validated.
Missing InitialInsight.

**unit** · 10/10 passed. Exit code 0.

- Passed · `Insight.Tests.RulesTests.RejectWholeBatch(invalid: "2026-06-01,A,pending,OMR,1")`
- Passed · `Insight.Tests.RulesTests.BatchAndGroupLimitsAreInclusive`
- Passed · `Insight.Tests.RulesTests.SumsBaisaWithoutFloatingPointAndExcludesDraftsAndUpperBoundary`
- Passed · `Insight.Tests.RulesTests.RejectWholeBatch(invalid: "2026-06-01,A,posted,USD,1")`
- Passed · `Insight.Tests.RulesTests.ScopeAndDate`
- Passed · `Insight.Tests.RulesTests.RejectWholeBatch(invalid: "2026-06-01,A,posted,OMR,1000000001")`
- Passed · `Insight.Tests.RulesTests.RejectWholeBatch(invalid: "2026-06-01,A,posted,OMR,-1")`
- Passed · `Insight.Tests.RulesTests.RejectWholeBatch(invalid: "2026-02-30,A,posted,OMR,1")`
- Passed · `Insight.Tests.RulesTests.RejectWholeBatch(invalid: "2026-06-01,A,draft,OMR,1.5")`
- Passed · `Insight.Tests.RulesTests.RefilterAndExportExactPostedAmounts`

http · no completed run recorded.

## [99831ba4ce81](https://github.com/GhaylStack/ghayl-insight/commit/99831ba4ce81e2a7401df6a0ee91430000940cc1)

Bilingual documentation, product metadata, XML and source provenance validated.
Missing InitialInsight.

unit · failed before a TRX report was produced. CA1068, S3358

http · no completed run recorded.

## Remaining checks

Re-run on the integrated head. Complete architecture, both web builds, live bilingual browser journeys, backup and restore, load tests and release verification. See [release scope](FEATURE-MATRIX.md).
