# المعمارية

تستدعي لوحة المؤسسة مسارات بإصدارات محددة داخل تطبيق واحد مقسّم إلى وحدات ASP.NET Core.

## مسار الطلب

1. `/insight` → `clients/dashboard/src/pages/insight.tsx`
2. `GET /api/v1/insight/records` · `POST /api/v1/insight/records`
3. `src/Modules/Insight/Modules.Insight` → `InsightDbContext` → PostgreSQL 18.7

تضم الصفحة 20 سجلًا على الأكثر.

## الصلاحيات والتخزين

`Permissions.Insight.Records.View` · `Permissions.Insight.Records.Manage`

تشترك المؤسسة المستأجرة في مساحة عمل واحدة. امنح الصلاحيات لمن يحق له الاطلاع على كامل سجلاتها فقط. استخدم مستأجرًا غير الجذر دون انتحال حساب آخر.

تفرض PostgreSQL فرادة الرمز الموحّد داخل المستأجر. يبدأ السجل بالإصدار 0. عند الخطأ 409 اجلب أحدث إصدار وراجع العملية قبل إعادة المحاولة.

يشترك الخادم وDbMigrator في تسجيل الوحدات. نفّذ الترحيلات عبر DbMigrator واستخدم مشاريع العقود للمراجع بين الوحدات.

[GitHub](https://github.com/GhaylStack/ghayl-insight/tree/main/src/Modules/Insight) · [التطوير](development.md)
