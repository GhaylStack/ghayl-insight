# Release review · مراجعة الإصدار

Development candidate only. The coordinator owns release gates and publication. See [evidence](docs/TEST-EVIDENCE.md) for command scope and revisions.

- [x] Pinned source, notices, Tajawal license, detached solution and initial schema checked in.
- [x] Review of three official competitor sources. No competitor code imported.
- [x] Local operator approval, scoped private reports, two metric tiles, filters, note, version history and authorized CSV implemented.
- [x] Release build with warnings as errors, 64 architecture, 10 domain and 3 HTTP tests after the route group correction.
- [x] Local PostgreSQL upgrade, second application and logical restoration rehearsal with synthetic records.
- [x] Local web builds, lint without errors, dependency scans, bilingual handbook and Chromium coverage.
- [ ] Obtain green hosted checks for the exact reviewed revision. Baseline Actions were blocked by billing. Commit `b29e42f` added release-branch pushes and the foundation review target to Product CI.
- [ ] Validate fresh Windows and Linux launches end to end, including serviced Docker images. Confirm the intended certificate chain on the build host.
- [x] Scope tenant lookups and cache fills independently. Check graceful shutdown, retry, partial SQL commits and staged replay in [regression evidence](docs/TEST-EVIDENCE.md#candidate-checks).
- [ ] Reconcile original historical fallback IDs only with their originating deployment and authorized operators. Neither an old catalog backup nor the original Linux event was available in this checkout. Review [audit recovery](docs/AUDIT-RECOVERY.md) before operational use.
- [ ] Review scope grants and retention with the operator. Sharing exposes the complete current source aggregates within the unit. Validate organizational classification before import.
- [ ] Complete accessibility review with assistive technology, representative concurrent load, full backup recovery and upgrade on deployment-like tenant copies.
- [ ] Coordinator review, release artifacts, checksums, rollback approval, deployment and smoke tests remain outstanding.

هذه نسخة للتطوير والمراجعة. اجتياز الفحوص المحلية لا يكفي للإطلاق. تبقى بوابات التحقق المستضاف والتشغيل النظيف ومراجعة التدقيق والإتاحة والأداء والاستعادة الفعلية واعتماد المنسّق. لم يُنشأ إصدار ولم يتم النشر.

- [x] Recheck I04, I07, I08 and I09 with Insight.Tests, ProductBoundaryTests and tests/insight/records.spec.ts on this candidate. Confirm owner-only history, reader warnings across sharing, and identical trimmed region totals on screen and in CSV.


## Windows review · 4201713

- [x] Release build, both clients, scoped tests, authenticated bilingual smoke and isolated database inventory restore. [Evidence](docs/TEST-EVIDENCE.md)
- [x] Complete [I01–I09](docs/ACCEPTANCE.md) on the documented synthetic fixtures.
- [ ] Confirm clean-host startup, deployment recovery, off-host recovery, accessibility, performance and CI at the final candidate.

- [x] Populated rollback impact and same-host database and object-store restore with tenant denials at d0d3b48. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Verify independent-host recovery and the exact reviewed commit in CI.

- [x] Both client builds and lint exited 0 at 271fc93. All 40 primary button color and focus states passed. [Details](docs/TEST-EVIDENCE.md)
