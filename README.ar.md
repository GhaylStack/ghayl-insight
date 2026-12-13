<p align="center">
  <a href="http://localhost:21443/?lang=ar"><img src="branding/showcase/cover-ar.svg" width="100%" alt="غيل إنسايت — تحليلات الأعمال"></a>
</p>

<p align="center" dir="rtl"><strong>اعرف المبيعات التي تدخل في إيرادات كل منطقة.</strong><br>
يحوّل المحلل بيانات مبيعات مراجعة إلى ملخص محفوظ للإيرادات المرحّلة بالريال العُماني حسب المنطقة.</p>

<p align="center" dir="rtl">
  <a href="http://localhost:21440/login?culture=ar-OM"><strong>افتح التجربة المحلية ←</strong></a> ·
  <a href="docs/ar/quickstart.md"><strong>شغّل التطبيق محليًا ←</strong></a>
</p>

<p align="center" dir="rtl">
  <a href="http://localhost:21443/?lang=ar">موقع التطبيق</a> ·
  <a href="docs/ar/product.md">جولة في التطبيق</a> ·
  <a href="http://localhost:21443/docs/ar/">الدليل المحلي</a> ·
  <a href="DEVELOPMENT.md">دليل المطوّر</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-insight/actions/workflows/ci.yml"><img alt="Product CI" src="https://github.com/GhaylStack/ghayl-insight/actions/workflows/ci.yml/badge.svg?branch=codex%2Finsight-release"></a>
</p>

<p align="center"><strong>العربية</strong> · <a href="README.md">English</a> · <a href="RELEASE-CHECKLIST.md">نسخة تطوير خاصة</a></p>

<div dir="rtl" lang="ar">

## استكشف غيل إنسايت

[![غيل إنسايت · تحليلات الأعمال](site/showcase/ar.webp)](site/showcase/ar.webp)

<p align="center" dir="rtl">
  <a href="site/showcase/en.webp">English</a> ·
  <a href="site/showcase/ar.webp">العربية</a> ·
  <a href="docs/ar/architecture.md">بنية النظام</a>
</p>

استخدم **لوحة الإدارة** لإعدادات المستأجر و**لوحة المؤسسة** للعمل اليومي. افتح [`/insight`](http://localhost:21440/insight) بعد تسجيل الدخول.

### جرّب التطبيق في المتصفح

تعمل روابط التجربة المحلية أثناء تشغيل خدماتها على هذا الجهاز. سجّل الدخول بحساب اختبار واستخدم بيانات تجريبية فقط.

استخدم الصفوف الثلاثة في دليل الاستخدام وتحقّق من استبعاد المسودة وأن مجموع الإيرادات المرحّلة 1.750 ريال عُماني.

## ما الذي يمكنك إنجازه؟

| المجال | جرّب بنفسك |
| --- | --- |
| فترة التقرير | حدّد الفترة بتوقيت مسقط مع استبعاد يوم النهاية |
| المبيعات | استبعد المسودات واجمع المبيعات المرحّلة بالبيسة |
| التفصيل | قارن إجمالي المبيعات وعدد المعاملات حسب المنطقة |
| التحديث | أنشئ مراجعة جديدة مع الاحتفاظ برمز التقرير |
| الإتاحة | شارك التقرير الخاص مع المخوّلين في الوحدة |

[دليل الاستخدام](docs/ar/product.md) · [القيود الحالية](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

### من سجلات المبيعات إلى تقرير المناطق

تُحسب المبالغ المرحّلة بالبيسة الصحيحة فقط. الحد 1000 صف و64000 محرف و50 مجموعة. احتفظ بالبيانات الأصلية بشكل منفصل.

![من سجلات المبيعات إلى تقرير المناطق · الفترة · البيانات · الإيراد · المناطق · المشاركة](branding/showcase/request-ar.svg)

## بنية النظام

![تتصل لوحة الإدارة ولوحة المؤسسة والهاتف الاختياري بواجهة الخادم](branding/showcase/architecture-ar.svg)

تتصل واجهتا الويب بخادم ASP.NET Core 11 الذي يعزل المستأجرين ويتحقق من الصلاحيات. تُحفظ البيانات في PostgreSQL والملفات في RustFS ويُستخدم Valkey للتخزين المؤقت. ينسّق Aspire تشغيل الخدمات محليًا.

[تعرّف على بنية التطبيق](docs/ar/architecture.md)

## ابدأ العمل · غيل إنسايت

### 1. جهّز بيئة العمل

استخدم نسخة المصدر المجهزة التي تتضمن الحل والترحيل. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس.

شغّل Docker أولًا. احتفظ بنسخة احتياطية من البيانات الدائمة والمفاتيح قبل الترقية.

### 2. افحص نسخة المصدر وشغّلها

من جذر المستودع في PowerShell، افحص المتطلبات ثم شغّل Aspire.

~~~powershell
.\run-local.cmd -CheckOnly
if ($LASTEXITCODE) { throw "Preflight" }
.\run-local.cmd
~~~

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/insight` · راجع المنفذ المخصص في Aspire.

### 3. اضبط صلاحيات الوصول

استخدم مستأجرًا غير الجذر دون انتحال حساب آخر. اربط صلاحيات الدور بمنح سارية لوحدة تنظيمية نشطة. التقرير خاص عند إنشائه، وتقتصر مشاركته على قرّاء الوحدة المخوّلين.

`Permissions.Insight.Records.View` · `Permissions.Insight.Records.Manage`

## جودة الإصدار والتحقق

[GitHub Actions](https://github.com/GhaylStack/ghayl-insight/actions) · [معايير القبول](docs/ACCEPTANCE.md) · [أدلة الاختبار](docs/TEST-EVIDENCE.md) · [قائمة الإصدار](RELEASE-CHECKLIST.md)

قبل النشر، راجع [القيود المعروفة](KNOWN-LIMITATIONS.md) و[دليل النشر الآمن](docs/DEPLOY-HTTPS.md). تحقّق من إعدادات الأسرار والنسخ الاحتياطي والاستعادة في بيئة التشغيل المستهدفة.

## الأدلة والمجتمع

| المهمة | الدليل |
| --- | --- |
| البدء وحل المشكلات | [المقدمة](docs/ar/introduction.md) · [التشغيل السريع](docs/ar/quickstart.md) · [دليل ويندوز](docs/WINDOWS-LOCAL.md) |
| استخدام التطبيق | [دليل الاستخدام](docs/ar/product.md) · [الدليل المحلي](http://localhost:21443/docs/ar/) |
| التطوير والاختبار | [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) |
| النشر والاستعادة | [النشر](docs/ar/deployment.md) · [التقدّم](PROGRESS.md) |
| الإبلاغ عن مشكلة | [المشكلات](https://github.com/GhaylStack/ghayl-insight/issues) · [الأمان](SECURITY.md) |

لبناء الدليل المحلي استخدم `npm install --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [حالة التحقق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[رخصة MIT](LICENSE) · [NOTICE](NOTICE) · [إشعارات الأطراف الأخرى](THIRD-PARTY-NOTICES.md)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.

</div>
