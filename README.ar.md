# غيل إنسايت

[English](README.md) · [GitHub](https://github.com/GhaylStack/ghayl-insight) · [Actions](https://github.com/GhaylStack/ghayl-insight/actions)

يحوّل المحلل بيانات مبيعات مراجعة إلى ملخص محفوظ للإيرادات المرحّلة بالريال العُماني حسب المنطقة.

**نسخة تطوير خاصة** · تحليلات الأعمال · `/insight`

## التشغيل المحلي

استخدم نسخة المصدر المجهزة التي تتضمن الحل والترحيل. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/insight` · راجع المنفذ المخصص في Aspire.

استخدم مستأجرًا غير الجذر دون انتحال حساب آخر. اربط صلاحيات الدور بمنح سارية لوحدة تنظيمية نشطة. التقرير خاص عند إنشائه، وتقتصر مشاركته على قرّاء الوحدة المخوّلين.

`Permissions.Insight.Records.View` · `Permissions.Insight.Records.Manage`

## أول تجربة

استخدم الصفوف الثلاثة في دليل الاستخدام وتحقّق من استبعاد المسودة وأن مجموع الإيرادات المرحّلة 1.750 ريال عُماني.

تُحسب المبالغ المرحّلة بالبيسة الصحيحة فقط. الحد 1000 صف و64000 محرف و50 مجموعة. احتفظ بالبيانات الأصلية بشكل منفصل.

## الدليل

[مقدمة](docs/ar/introduction.md) · [التشغيل السريع](docs/ar/quickstart.md) · [دليل الاستخدام](docs/ar/product.md) · [المعمارية](docs/ar/architecture.md) · [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) · [النشر](docs/ar/deployment.md) · [القيود المعروفة](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

لبناء الدليل المحلي استخدم `npm install --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [حالة التحقق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.
