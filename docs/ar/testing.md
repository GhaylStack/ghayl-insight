# الاختبارات

نفّذ الفحوص على نسخة مصدر واحدة مع تشغيل Docker لاختبارات التكامل.

## الفحوص المحددة

```sh
dotnet build src/GhaylInsight.slnx -c Release -warnaserror
dotnet test src/Tests/Insight.Tests/Insight.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~ProductBoundaryTests"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/insight/records.spec.ts
```

يُنفذ الأمران الأخيران داخل مجلد لوحة المؤسسة. تحاكي اختبارات Playwright استجابات الخادم. للتحقق من الحفظ الفعلي شغّل اختبارات التكامل وكرّر الخطوات في [التطبيق المحلي](quickstart.md).

## القبول اليدوي

1. استخدم الصفوف الثلاثة في دليل الاستخدام وتحقّق من استبعاد المسودة وأن مجموع الإيرادات المرحّلة 1.750 ريال عُماني.
2. سجّل الدخول بمستأجر آخر وتأكد من تعذر قراءة السجل الأول. كرّر الكتابة دون الصلاحية اللازمة وتحقق من الرفض.
3. أعد التحميل بعد إعادة تشغيل الخادم. اختبر اتجاه العربية والإنجليزية والمظهرين وعرض الهاتف ومؤشر التركيز بلوحة المفاتيح.

وثّق معرّف النسخة ورابط التشغيل والنتائج والفحوص المتجاوزة. يعرض الدليل أوامر الاختبار والسلوك المتوقع. تحقّق من النتائج في [GitHub Actions](https://github.com/GhaylStack/ghayl-insight/actions).

## اختبار اللوحة الفعلي

استخدم تثبيتًا محليًا مؤقتًا بعد تشغيل DbMigrator وتهيئة البيانات. شغّل الخادم على `http://127.0.0.1:5030` واللوحة على `http://localhost:5174` مع توجيهها إلى الخادم نفسه عبر `VITE_API_BASE_URL` عند استخدام Vite. أبق البريد محليًا. ثبّت تبعيات اللوحة المقفلة وChromium. مرّر كلمة مرور الجذر المحلية عبر متغير البيئة `INSIGHT_TEST_ROOT_PASSWORD` واضبط `INSIGHT_DISPOSABLE=yes` للعملية فقط. لا تحفظ أسرارًا في المستودع.

نفّذ `node scripts/verify-insight-live.cjs`. ينشئ الاختبار مستأجرًا ووحدة ويسجّل الدخول في Chromium بالإنجليزية والعربية ويحفظ تقريرين ويعيد فتحهما ويصفّي مسقط ويتحقّق من CSV. يجب أن يساوي مجموع كل تقرير ١٧٥٠ بيسة. يقيس الاختبار زمن ٣٠ طلبًا متتابعًا محليًا. نفّذ اختبار الضغط منفصلًا وتخلّص من موارد الاختبار المعزولة بعد المراجعة.
