# Ghayl Insight | ذكاء الأعمال

An operations manager needs regional revenue for a specific period. An analyst needs one definition of revenue that remains consistent across reports. Both need to see the active filters, data source and refresh time.

## Evidence from competitors

The documented capabilities below come from first-party materials reviewed before implementation. They were not tested against deployed instances. The decisions and feature priorities are proposals.

| Product and primary source | Documented capability | Decision for Insight |
| --- | --- | --- |
| [Metabase query builder](https://www.metabase.com/docs/latest/questions/query-builder/editor) | Lets users select data, filter, summarize, group, preview and limit results. | Offer a short guided path from approved dataset to grouped result. Defer joins until their effect on totals is explainable. |
| [Apache Superset](https://github.com/apache/superset) | Defines shared dimensions and metrics in a semantic layer and provides a visual chart builder. | Store metric definitions centrally with units and versions. Reports reference these definitions by ID. |
| [Redash dashboard editor](https://redash.io/help/user-guide/dashboards/dashboard-editing/) | Combines existing visualizations with text widgets. | Let managers save a chart with a short explanation and active filters. Reuse the report definition when composing dashboards. |

[Metabase licensing](https://www.metabase.com/license) distinguishes AGPL open source and commercial arrangements including embedding. Superset lists Apache-2.0. [Redash](https://github.com/getredash/redash) lists BSD-2-Clause and a separate borders license. No embedded competitor, code, maps or copied UI. Review notices and asset-specific terms before any future reuse.

## Proposed feature priorities

| Priority | Deliverable | Reason |
| --- | --- | --- |
| P0 | Operator-approved local dataset, typed metric and dimension catalog, date filter, grouped table and chart, saved report, source timestamp | Reproduces one trusted business answer without query authoring. |
| P1 | Reusable dashboard tiles, shared filters, permission-checked sharing, refresh history and scoped CSV export | Lets a team repeat the review with clear freshness and access boundaries. |
| P2 | Read-only connectors, reviewed joins and scheduled reports | Adds operational value after access, cardinality and delivery checks are in place. |

## First useful workflow and acceptance tests

Use a locally imported sales fixture. Define revenue as the sum of posted amounts in OMR baisa. Use Asia/Muscat and a date-only field and an exclusive upper bound. Save dataset version, metric version, dimension and filter values. Apply authorization on every run.

1. In organization A add posted June rows Muscat 1000, Muscat 250, Dhofar 500, a draft Muscat 9000 and a posted July 1 Muscat 400. Add a June Muscat 7000 row for organization B. Query A from June 1 through June 30. Expect Muscat OMR 1.250, Dhofar OMR 0.500 and total OMR 1.750 in both chart and table.
2. Save and reopen. Expect identical filter values, dataset timestamp and totals. Remove dataset access and reopen again. Return no chart, cached values or export. Scope caches by authorization and source version.
3. Reject unknown metrics, raw SQL fields, invalid ranges and unapproved dimensions before evaluating data. Only allow typed operations and server-owned field mappings. Limit input size, result groups and execution time.
4. A period with no rows shows an empty state. A posted zero displays zero. Reject mixed currencies for this metric and flag malformed amounts during import.

## Local operation and limits

Use Arabic and English metric names sharing one ID. In RTL layouts mirror controls, isolate currency values and preserve chronological order. Provide a keyboard-readable table alongside the chart. Keep source data, report definitions and caches on the operator’s host.

No arbitrary SQL, user expressions, unrestricted uploads or external data transfer in this slice. A timestamp describes source freshness. This workflow makes no real-time or forecasting guarantee.

## Workflow review · 2026-12-14

[Metabase’s query builder](https://www.metabase.com/docs/latest/questions/query-builder/editor) documents filtering and grouping summaries by dimension. Insight compares the already authorized regional aggregates of two compatible saved reports. The comparison makes absent groups explicit and tests a one-baisa difference separately from a posted-row difference. This is a documentation review only. No competitor code or assets were used.
