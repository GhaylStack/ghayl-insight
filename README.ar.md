<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-insight/"><img src="branding/showcase/cover-ar.svg" width="100%" alt="غيل إنسايت — تحليلات الأعمال"></a>
</p>

<p align="center" dir="rtl"><strong>من الرقم في التقرير إلى مصدره.</strong><br>
اجمع المبيعات المرحّلة حسب المنطقة والفترة، وراجع وقت الاستيراد قبل مشاركة التقرير. يستطيع فريقك تفسير فرق الإجماليات دون إعادة جمع ملفات الفروع.</p>

<p align="center" dir="rtl">
  <a href="https://ghaylstack.github.io/ghayl-insight/#case"><strong>جرّب المثال ←</strong></a> ·
  <a href="https://github.com/GhaylStack/ghayl-insight/releases/download/source-2026.12/ghayl-insight-2026.12-source.zip"><strong>نزّل المصدر ZIP</strong></a> ·
  <a href="https://ghaylstack.github.io/ghayl-insight/#start"><strong>شغّل التطبيق محليًا ←</strong></a>
  · <a href="https://github.com/GhaylStack/ghayl-insight/releases/download/source-2026.12/ghayl-insight-2026.12-source.zip.sha256">SHA-256</a>
</p>

<p align="center" dir="rtl">
  <a href="https://ghaylstack.github.io/ghayl-insight/#modules">المميزات</a> ·
  <a href="https://ghaylstack.github.io/ghayl-insight/#records">بيانات المثال</a> ·
  <a href="https://ghaylstack.github.io/ghayl-insight/#architecture">بنية النظام</a> ·
  <a href="https://ghaylstack.github.io/ghayl-insight/docs/ar/">دليل المطوّر</a> ·
  <a href="START-HERE.md">التجربة دون اتصال</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-insight/actions/workflows/ci.yml"><img alt="اختبارات المنتج" src="https://github.com/GhaylStack/ghayl-insight/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/GhaylStack/ghayl-insight/actions/workflows/compose-acceptance.yml"><img alt="قبول الحاويات" src="https://github.com/GhaylStack/ghayl-insight/actions/workflows/compose-acceptance.yml/badge.svg?event=pull_request"></a>
  <a href="https://github.com/GhaylStack/ghayl-insight/actions/workflows/pages/pages-build-deployment"><img alt="نشر الصفحات" src="https://github.com/GhaylStack/ghayl-insight/actions/workflows/pages/pages-build-deployment/badge.svg?branch=main"></a>
</p>

<p align="center"><strong>العربية</strong> · <a href="README.md">English</a> · <a href="RELEASE-CHECKLIST.md">قائمة الإصدار</a></p>

<div dir="rtl" lang="ar">

## استكشف غيل إنسايت

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-insight/#tour">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="site/showcase/desktop-ar-dark.png">
      <img src="site/showcase/desktop-ar-light.png" width="100%" alt="غيل إنسايت · تحليلات الأعمال">
    </picture>
  </a>
</p>

<p align="center" dir="rtl">
  <a href="site/showcase/desktop-en-light.png">English</a> ·
  <a href="site/showcase/desktop-ar-light.png">العربية</a> ·
  <a href="docs/ar/architecture.md">بنية النظام</a>
</p>

استخدم **لوحة الإدارة** لإعدادات المستأجر و**لوحة المؤسسة** للعمل اليومي. افتح `/insight` بعد تسجيل الدخول.

### جرّب التطبيق في المتصفّح

**[إقفال الربع الثاني](https://ghaylstack.github.io/ghayl-insight/#case)** · أرسل فرع مسقط كشفًا يتضمّن صفقة قيد المراجعة. غيّر المنطقة وقارن كشف الفرع بالمبيعات المرحّلة في الربع الثاني، ثم تتبّع سبب الفرق.

[تمرين إضافي](https://ghaylstack.github.io/ghayl-insight/#example). بدّل العرض من الإيراد إلى عدد الصفوف المرحّلة. لاحظ كيف يختلف مبلغ المبيعات حتى مع تساوي عدد الصفوف. استخدم زر الإعادة للبدء من جديد. تعمل التجربة ببيانات افتراضية دون حساب.

### أول مهمة بعد التشغيل المحلي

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

نزّل [مصدر 2026.12](https://github.com/GhaylStack/ghayl-insight/releases/download/source-2026.12/ghayl-insight-2026.12-source.zip) و[ملف التحقق](https://github.com/GhaylStack/ghayl-insight/releases/download/source-2026.12/ghayl-insight-2026.12-source.zip.sha256). قارن بصمة الملف قبل فكّه وفق [خطوات البدء](START-HERE.md).

فكّ ملف المصدر في مسار قصير. افتح `site/index.html` لتجربة المثال دون اتصال. لتشغيل التطبيق كاملًا استخدم بيئة تطوير معزولة. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس. يعكس الدليل المضمّن في الملف نسخة الإصدار. يتوفّر [المثال الأحدث](https://ghaylstack.github.io/ghayl-insight/#case) على الموقع.

شغّل Docker أولًا. قبل الترقية، احتفظ بنسخة احتياطية من البيانات الدائمة والمفاتيح وراجع [تعليمات ملكية قاعدة البيانات](deploy/docker/README.md).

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

اجتاز [إصدار المصدر 2026.12](https://github.com/GhaylStack/ghayl-insight/releases/tag/source-2026.12) سبعة فحوص معزولة، منها صلاحيات قاعدة البيانات والكتابة بعد الاستعادة. لم تشمل الفحوص تكاملات موقعك أو الأجهزة الميدانية أو بيئة الإنتاج.

[اختبارات التطبيق](https://github.com/GhaylStack/ghayl-insight/actions/runs/49371661620) · [النشر والاستعادة](https://github.com/GhaylStack/ghayl-insight/actions/runs/49371661743)

[GitHub Actions](https://github.com/GhaylStack/ghayl-insight/actions) · [معايير القبول](docs/ACCEPTANCE.md) · [سجل الاختبارات السابق](docs/TEST-EVIDENCE.md) · [قائمة الإصدار](RELEASE-CHECKLIST.md)

قبل النشر، راجع [القيود المعروفة](KNOWN-LIMITATIONS.md) و[دليل النشر الآمن](docs/DEPLOY-HTTPS.md). تحقّق من إعدادات الأسرار والنسخ الاحتياطي والاستعادة في بيئة التشغيل المستهدفة.

## الأدلة والمجتمع

| المهمة | الدليل |
| --- | --- |
| البدء وحل المشكلات | [المقدمة](docs/ar/introduction.md) · [التشغيل السريع](https://ghaylstack.github.io/ghayl-insight/docs/ar/quickstart/) · [دليل ويندوز](docs/WINDOWS-LOCAL.md) |
| استخدام التطبيق | [دليل الاستخدام](docs/ar/product.md) · [الدليل المنشور](https://ghaylstack.github.io/ghayl-insight/docs/ar/) |
| التطوير والاختبار | [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) |
| النشر والاستعادة | [النشر](docs/ar/deployment.md) · [التقدّم](PROGRESS.md) |
| الإبلاغ عن مشكلة | [المشكلات](https://github.com/GhaylStack/ghayl-insight/issues) · [الأمان](SECURITY.md) |

لبناء الدليل المحلي استخدم `npm ci --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [سجل الاختبارات السابق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[رخصة MIT](LICENSE) · [NOTICE](NOTICE) · [إشعارات الأطراف الأخرى](THIRD-PARTY-NOTICES.md)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.

</div>
