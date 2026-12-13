# Insight audit recovery

The API drains both memory queues on graceful shutdown with an independent 15-second primary-write deadline. DbMigrator disables background workers, so it drains provisioning changes at the end of a write command. Keep SQL available throughout shutdown. A batch receives up to three SQL attempts before local fallback. A failed fallback raises an exception and the handoff remains incomplete. Check the migrator's content root after a catalog-only run when the audit schema has yet to be created.

## Reconcile a fallback file

1. Stop writes and allow a graceful shutdown. Identify the deployment, tenant catalog and time interval. Back up the database and original file. Restrict access to the service and authorized operators.
2. Inspect the closed daily file under the emitting host’s content root in `audit-dlq/audit-dlq-YYYY-MM-DD.jsonl`. Verify provenance and tenant IDs before staging. A null tenant is a root event. Restore missing registrations and SQL connectivity first.
3. In the API content root, stage a verified copy under a unique name such as `audit-dlq/audit-dlq-YYYY-MM-DD-01.jsonl.replay`. Start one API instance with exclusive access to the directory. The worker reads only this pattern. Matching previously committed IDs are safe to replay.
4. Confirm the staged copy becomes `.replay.done`. Compare IDs, tenant, actor, type, timestamps and payload against tenant-authorized SQL records. Reconcile completed downloads with the corresponding tenant’s export events in `insight."ReportEvents"`. Apply the operator’s audit retention policy.
5. An incomplete file retains its replay suffix. An earlier batch may have committed. Investigate conflicting IDs and recover damaged input from a trusted backup. Keep the original evidence.

## Limits

Ordinary events can be evicted under extreme queue pressure. Forced termination, a shutdown timeout, disk exhaustion or simultaneous storage failures can prevent durable storage. A save interceptor records attempted changes. Use transactional report events to establish completed actions. The original historical incident requires its own event and logs for individual reconciliation.

## استعادة سجل التدقيق

أوقف الكتابة وأغلق الخدمة إغلاقًا عاديًا مع إبقاء قاعدة البيانات متاحة. احفظ نسخة محمية من القاعدة ومن ملف التدقيق في مجلد `audit-dlq` الخاص بالخدمة التي أنشأته. تحقّق من المصدر وهوية المستأجر والبيئة، ولا تُدخل سجلات من قاعدة أخرى. عند غياب معرّف المستأجر في حقل قيمته `null` تعود العملية إلى المستأجر الجذري.

بعد إصلاح الاتصال وتوافر مخطط التدقيق، ضع نسخة موثوقة باسم فريد مثل `audit-dlq-YYYY-MM-DD-01.jsonl.replay` في مجلد التدقيق الخاص بواجهة الخدمة. شغّل نسخة واحدة منها. بعد ظهور اللاحقة `.done` طابق معرّفات الأحداث والجهة والفاعل والأوقات والمحتوى مع قاعدة البيانات. إذا بقيت اللاحقة `.replay` فتحقق من السجل والنسخة الاحتياطية قبل المحاولة التالية. قد تكون دفعات سابقة قد حُفظت. لا يضمن الإيقاف القسري أو تعطل التخزينين معًا سلامة الأحداث المعلّقة.
