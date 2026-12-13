# Insight acceptance register

Scope follows [PR 1](https://github.com/GhaylStack/ghayl-insight/pull/1). The [implementation draft](https://github.com/GhaylStack/ghayl-insight/pull/2) remains private. The final live harness is `89fb468` for application `58d1049`. Status applies to synthetic data and the test environment in the linked evidence. No launch approval is implied. The 12 live reader samples cover width, keyboard focus, language, theme and totals. Owner import and history were exercised once per language. The incompatible definition uses a mocked response because the server rejects unsupported input.

| ID | Priority | Criterion | Status | Remaining work | Owner | Tested SHA | Evidence path | Blocker |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| I01 | P0 | Check live tenant, unit and actor grants. Exclude the other unit’s 7,000 baisa and metadata. Deny anonymous, root and impersonated requests. | proved | None in tested scope | Insight API | 357607e, 58d1049 | [API](TEST-EVIDENCE.md#candidate-checks) | none |
| I02 | P0 | Reject invalid batches atomically. Exercise 1,000 rows, 64,000 characters and 50 regions and each limit plus one. | proved | None in tested scope | Insight API | 357607e, 58d1049 | [API](TEST-EVIDENCE.md#candidate-checks) | none |
| I03 | P0 | Resolve two bilingual metric IDs and one dimension. Reject unapproved expressions and SQL. Preserve 10¹² baisa exactly. | proved | None in tested scope | Insight API | 357607e, 58d1049 | [API](TEST-EVIDENCE.md#candidate-checks) | none |
| I04 | P0 | Use inclusive/exclusive Muscat dates and trimmed ordinal region. Show June 1.750 OMR, explicit zero and empty states. Reject reversed and empty periods. | proved | None in tested scope | Insight UI | 357607e, 58d1049 | [UI](TEST-EVIDENCE.md#candidate-checks) | none |
| I05 | P0 | Race a same-code save and check one conflict. Reopen original totals, source version and period after refresh. Label missing source time. | proved | None in tested scope | Insight API | 357607e, 58d1049 | [API](TEST-EVIDENCE.md#candidate-checks) | none |
| I06 | P1 | Share one filter across both tiles. Show Muscat 1.250/2, reset to 1.750/3, restore saved filters and flag incompatible definitions. | proved | None in tested scope | Insight UI | 357607e, 58d1049 | [UI](TEST-EVIDENCE.md#candidate-checks) | none |
| I07 | P1 | Require sharing and current grants. Deny withdrawn readers and remove the preview and export controls on reauthorization in the same browser. | proved | None in tested scope | Insight UI | 357607e, 58d1049 | [UI](TEST-EVIDENCE.md#candidate-checks) | none |
| I08 | P1 | Retain prior results after failure and show warnings. Record actor, version, time, result and reason. Successful retry creates one revision. | proved | None in tested scope | Insight UI | 357607e, 58d1049 | [UI](TEST-EVIDENCE.md#candidate-checks) | none |
| I09 | P1 | Reauthorize and audit filtered CSV. Verify totals, dates, version, units, Arabic, quoted and formula-like names. Exclude raw rows. | proved | None in tested scope | Insight API | 357607e, 58d1049 | [API](TEST-EVIDENCE.md#candidate-checks) | none |

An authorized operator classifies each five-field extract. The input contains no unit identifier. Sharing covers all approved aggregates in the version. The paired tiles use the saved primary metric for ordering. An idle session observes withdrawal on a fresh request or active polling. Prior downloads cannot be recalled.

See [operational gates](../RELEASE-CHECKLIST.md) and [audit recovery](AUDIT-RECOVERY.md). I10 remains deferred.
