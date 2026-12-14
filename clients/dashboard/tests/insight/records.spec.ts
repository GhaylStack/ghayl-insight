import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
import { installShellMocks } from "../helpers/shell-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";

for (const language of ["en-US", "ar-OM"]) {
  test(`report board isolates current comparable data ${language}`, async ({ page }) => {
    const ar = language === "ar-OM";
    await page.setViewportSize({ width: ar ? 375 : 1280, height: 900 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**", ["Permissions.Insight.Records.View"]);
    const units = [{ id: "a", name: "East" }, { id: "b", name: "West" }];
    let version = 1;
    let revoked = false;
    let hidden = false;
    await page.route("**/api/v1/insight/records**", route => {
      expect(route.request().method()).toBe("GET");
      if (revoked) return route.fulfill({ status: 403, json: {} });
      const items = ["ONE", "TWO", "THREE", "FOUR", "FIVE", "COUNT", "WEST", "OLD", "DAY", "FILTER", "FAIL", "AX-01", "AX-02"]
        .filter(code => !hidden || code !== "TWO").map(code => {
          const amount = code === "ONE" ? version * 1000 : 4000;
          return { id: code, code: code.startsWith("AX-") ? "SHARED" : code, unitId: code === "WEST" ? "b" : "a", version,
            shared: true, owned: false, history: [], refreshFailed: code === "FAIL",
            data: {
              metric: code === "COUNT" ? "posted-count-v1" : "posted-omr-v1",
              dimension: code === "OLD" ? "city" : "region", datasetVersion: code + version,
              from: code === "DAY" ? "2026-06-02" : "2026-06-01", until: "2026-07-01",
              region: code === "FILTER" ? "Muscat" : null, importedAt: "2026-07-02T10:30:00Z",
              sourceRows: 7, totalBaisa: amount, groups: [{ name: "Muscat", count: 7, baisa: amount }],
            } };
        });
      return route.fulfill({ json: { units, items, more: false } });
    });
    await page.goto("/insight?culture=" + language);
    const board = page.getByRole("region", { name: ar ? "مقارنة التقارير" : "Compare reports" });
    const box = (code: string) => board.getByRole("checkbox", { name: new RegExp(code) });
    const chart = board.getByRole("figure");
    const refresh = page.getByRole("button", { name: ar ? "تحديث" : "Refresh", exact: true });
    await expect(box("WEST|FAIL|OLD")).toHaveCount(0);
    await expect(box("SHARED")).toHaveCount(2);
    for (const id of ["AX-01", "AX-02"]) {
      await box("SHARED.*" + id).check();
      await expect(chart.locator("dt").filter({ hasText: id })).toHaveCount(1);
    }
    for (const id of ["AX-01", "AX-02"]) await box("SHARED.*" + id).uncheck();
    await expect(chart).toHaveCount(0);
    await box("ONE").press("Space");
    for (const code of ["COUNT", "DAY", "FILTER"]) await expect(box(code)).toBeDisabled();
    for (const code of ["TWO", "THREE", "FOUR"]) await box(code).check();
    await expect(box("FIVE")).toBeDisabled();
    await expect(chart.locator("dd")).toHaveCount(4);
    const bar = chart.locator("dd div").first();
    await expect(bar).toHaveAttribute("style", /25%/);
    version = 2;
    await refresh.click();
    await expect(bar).toHaveAttribute("style", /50%/);
    await expect(chart).toContainText("ONE2");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    hidden = true;
    await refresh.click();
    await expect(box("ONE")).not.toBeChecked();
    await expect(box("TWO")).toHaveCount(0);
    await expect(chart).toHaveCount(0);
    await box("COUNT").check();
    await expect(chart.locator("dd")).toHaveText(new Intl.NumberFormat(language).format(7));
    await board.getByRole("combobox").selectOption("b");
    await expect(chart).toHaveCount(0);
    await expect(box("ONE")).toHaveCount(0);
    await box("WEST").check();
    await page.reload();
    await expect(box("ONE")).toBeVisible();
    await expect(chart).toHaveCount(0);
    await box("ONE").check();
    revoked = true;
    await refresh.click();
    await expect(board).toHaveCount(0);
    await expect(page.getByRole("article")).toHaveCount(0);
  });

  test(`regional differences distinguish missing groups and reported zeroes ${language}`, async ({ page }) => {
    const ar = language === "ar-OM";
    await page.setViewportSize({ width: ar ? 360 : 1280, height: 900 });
    await seedAuthedSession(page, TEST_USER);
    await page.addInitScript(dark => localStorage.setItem("GhaylInsight.theme", dark ? "dark" : "light"), ar);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**", ["Permissions.Insight.Records.View"]);
    const items = ["RIGHT", "LEFT", "OTHER", "ROW1", "ROW2"].map(code => {
      const base = code === "LEFT" || code === "ROW1";
      const groups = base ? [{ name: "Muscat", count: 5, baisa: 2001 }, { name: "ظفار", count: 1, baisa: 0 }]
        : [{ name: "Muscat", count: 2, baisa: 2000 }, { name: "Sohar", count: 1, baisa: 1000 }];
      return { id: code, code, unitId: "u", version: 1, owned: false, shared: true, history: [],
        data: { metric: code.startsWith("ROW") ? "posted-count-v1" : "posted-omr-v1", dimension: "region",
          datasetVersion: code, from: "2026-06-01", until: "2026-07-01", importedAt: "2026-07-02T08:00:00Z",
          region: null, sourceRows: 6, totalBaisa: base ? 2001 : 3000, groups } };
    });
    await mockJsonResponse(page, "**/api/v1/insight/records**", { items, more: false, units: [{ id: "u", name: "Test" }] });
    await page.goto("/insight?culture=" + language);
    const board = page.getByRole("region", { name: ar ? "مقارنة التقارير" : "Compare reports" });
    const toggle = (code: string) => board.getByRole("checkbox", { name: new RegExp(code) }).press("Space");
    const table = board.getByRole("table");
    const signed = new Intl.NumberFormat(language, { signDisplay: "exceptZero", minimumFractionDigits: 3, maximumFractionDigits: 3 });
    const cells = (name: string) => table.locator("tbody tr").filter({ hasText: name }).locator("td");
    await toggle("LEFT");
    await expect(table).toHaveCount(0);
    await toggle("RIGHT");
    await expect(table.locator("tbody tr").first()).toContainText("Sohar");
    await expect(cells("Muscat").last()).toHaveText(signed.format(-0.001));
    await expect(cells("ظفار").nth(1)).toHaveText(ar ? "لا توجد مجموعة" : "No group");
    await expect(cells("ظفار").first()).toHaveText(signed.format(0));
    await expect(table.locator("tfoot td").last()).toHaveText(signed.format(0.999));
    await board.getByRole("button", { name: ar ? "تبديل التقريرين" : "Swap reports" }).press("Enter");
    await expect(table.locator("tfoot td").last()).toHaveText(signed.format(-0.999));
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    await toggle("OTHER");
    await expect(table).toHaveCount(0);
    for (const code of ["OTHER", "RIGHT", "LEFT", "ROW1", "ROW2"]) await toggle(code);
    await expect(cells("Muscat").last()).toHaveText(new Intl.NumberFormat(language).format(-3));
  });

  test(`owner compares authorized revisions over the same period ${language}`, async ({ page }, testInfo) => {
    await page.setViewportSize({ width: language === "ar-OM" ? 375 : 1280, height: 900 });
    await page.addInitScript(dark => localStorage.setItem("GhaylInsight.theme", dark ? "dark" : "light"), language === "ar-OM");
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**", ["Permissions.Insight.Records.View"]);
    const before = {
      from: "2026-06-01", until: "2026-07-01", metric: "posted-omr-v1", dimension: "region", region: null,
      datasetVersion: "a".repeat(64), importedAt: "2026-07-02T00:00:00Z", totalBaisa: 1750, sourceRows: 3,
      groups: [{ name: "Muscat", count: 2, baisa: 1250 }, { name: "ظفار", count: 1, baisa: 500 }],
    };
    const after = {
      ...before, datasetVersion: "b".repeat(64), totalBaisa: 1550,
      groups: [{ name: "Muscat", count: 3, baisa: 1550 }, { name: "Sohar", count: 1, baisa: 0 }],
    };
    const report = {
      id: "one", code: "JUNE", version: 2, owned: true, shared: false,
      history: [{ version: 1, at: before.importedAt, action: "save" }],
      data: { ...after, region: "Sohar", totalBaisa: 0, groups: [after.groups[1]] },
    };
    let revoked = false;
    let mismatched = false;
    let comparisons = 0;
    await page.route("**/api/v1/insight/records**", route => {
      const url = new URL(route.request().url());
      if (url.pathname.endsWith("/records")) return route.fulfill({ json: { units: [], items: revoked ? [] : [report] } });
      if (url.searchParams.get("revision") === "1") return route.fulfill({ json: before });
      comparisons++;
      expect(url.searchParams.get("revision")).toBe("2");
      expect(url.searchParams.get("region")).toBe("");
      expect(url.searchParams.get("from")).toBe(before.from);
      expect(url.searchParams.get("until")).toBe(before.until);
      if (revoked) return route.fulfill({ status: 404, json: {} });
      return route.fulfill({ json: mismatched ? { ...after, metric: "posted-count-v1" } : after });
    });
    await page.goto("/insight?culture=" + language);
    const article = page.getByRole("article");
    const label = language === "ar-OM" ? "مقارنة بالإصدار الحالي" : "Compare with current version";
    const toggle = article.getByRole("button", { name: label });
    await article.locator("select").selectOption("1");
    await expect(toggle).toBeVisible();
    expect(comparisons).toBe(0);
    await toggle.press("Enter");
    const summary = article.getByRole("region", { name: label });
    const amount = new Intl.NumberFormat(language, { style: "currency", currency: "OMR", signDisplay: "exceptZero" });
    await expect(summary.locator("strong").first()).toHaveText(amount.format(-0.2));
    await expect(summary.locator("strong").last()).toHaveText((1).toLocaleString(language, { signDisplay: "exceptZero" }));
    await summary.locator("summary").press("Enter");
    const lines = summary.getByRole("listitem");
    await expect(lines).toHaveCount(3);
    await expect(lines.first()).toContainText("ظفار");
    await expect(lines.first()).toContainText(amount.format(-0.5));
    await expect(lines.nth(1)).toContainText(amount.format(0.3));
    await expect(lines.last()).toContainText("Sohar");
    await expect(article.getByText(/CSV/)).toHaveCount(0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    await summary.screenshot({ path: testInfo.outputPath("comparison.png") });
    await toggle.click();
    await expect(summary).toHaveCount(0);
    mismatched = true;
    await toggle.click();
    await expect(article.getByRole("alert")).toBeVisible();
    await expect(summary).toHaveCount(0);
    await toggle.click();
    revoked = true;
    await toggle.click();
    await expect(article).toHaveCount(0);
  });
}

for (const language of ["ar-OM", "en-US"]) {
  test(`unsupported source definition blocks both tiles and download ${language}`, async ({ page }) => {
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**", ["Permissions.Insight.Records.View"]);
    await mockJsonResponse(page, "**/api/v1/insight/records**", {
      units: [], more: false,
      items: [{
        id: "old", code: "OLD", version: 1, shared: true, owned: false, history: [],
        data: { from: "2026-01-01", until: "2026-02-01", dimension: "other", metric: "posted-omr-v1", groups: [] },
      }],
    });
    await page.goto("/insight?culture=" + language);
    const article = page.getByRole("article");
    await expect(article.getByRole("alert")).toHaveText(language === "ar-OM"
      ? "لا يمكن عرض هذا المقياس أو البُعد في البطاقتين." : "The tiles cannot display this metric or dimension.");
    await expect(article.locator("strong,table")).toHaveCount(0);
    await expect(article.getByText(/CSV/)).toHaveCount(0);
  });
}

for (const manage of [false, true]) {
  test("mocked product permissions, manage=" + manage, async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    const grants = ["Permissions.Insight.Records.View"];
    if (manage) grants.push("Permissions.Insight.Records.Manage");
    await mockJsonResponse(page, "**/api/v1/identity/permissions**", grants);
    await mockJsonResponse(page, "**/api/v1/insight/records**", {
      items: [], more: false, today: "2026-06-10",
    });
    await page.goto("/insight");
    await expect(page.getByText("No records on this page.")).toBeVisible();
    await expect(page.locator('input[name="code"]')).toHaveCount(manage ? 1 : 0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  });
}

for (const width of [375, 768, 1280]) {
  for (const language of ["ar-OM", "en-US"]) {
    for (const theme of ["dark", "light"]) {
      test(`mocked tiles ${width} ${language} ${theme}`, async ({ page }, testInfo) => {
        await page.setViewportSize({ width, height: 900 });
        await page.addInitScript(mode => localStorage.setItem("GhaylInsight.theme", mode), theme);
        await seedAuthedSession(page, TEST_USER);
        await installShellMocks(page);
        await mockJsonResponse(page, "**/api/v1/identity/permissions**", ["Permissions.Insight.Records.View"]);
        const data = {
          from: "2026-06-01", until: "2026-07-01", metric: "posted-omr-v1", dimension: "region", totalBaisa: 1750,
          sourceRows: 5, datasetVersion: "a".repeat(64), importedAt: "2026-07-02T00:00:00Z",
          groups: [{ name: "Muscat", baisa: 1250, count: 2 }, { name: "ظفار", baisa: 500, count: 1 }],
        };
        const route = "**/api/v1/insight/records**";
        await mockJsonResponse(page, route, {
          units: [{ id: "a", name: "Sales", arabicName: "المبيعات" }], more: false,
          items: [{ id: "one", unitId: "a", code: "JUNE", version: 1, shared: true, owned: false, data, refreshFailed: true, history: [] }],
        });
        await mockJsonResponse(page, "**/records/one?**", {
          ...data, groups: [data.groups[0]], totalBaisa: 1250, region: "Muscat",
        });
        await page.goto("/insight?culture=" + language);
        const article = page.getByRole("article").filter({ hasText: "JUNE" });
        await expect(article.locator("select,button[aria-expanded]")).toHaveCount(0);
        await expect(article.getByRole("row")).toHaveCount(3);
        await expect(article.getByRole("alert")).toHaveText(language === "ar-OM"
          ? "تعذّر الاستيراد. بقيت النتائج السابقة." : "Invalid import. Previous results retained.");
        await expect(page.locator("html")).toHaveAttribute("dir", language === "ar-OM" ? "rtl" : "ltr");
        expect(await page.evaluate(() => document.documentElement.classList.contains("dark"))).toBe(theme === "dark");
        expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
        await page.screenshot({ path: testInfo.outputPath("tiles.png"), fullPage: true });
        const region = article.locator('input[name="region"]');
        await region.fill("Muscat");
        await region.press("Enter");
        await expect(article.getByRole("row")).toHaveCount(2);
        await article.locator('button[type="reset"]').click();
        await expect(article.getByRole("row")).toHaveCount(3);
        await mockJsonResponse(page, route, { items: [], units: [], more: false });
        await page.route("**/records/one/csv?**", route => route.fulfill({ status: 404, json: {} }));
        await article.getByText(/CSV/).click();
        await expect(article).toHaveCount(0);
        await page.reload();
        await expect(page.locator("section h1")).toBeVisible();
        await expect(article).toHaveCount(0);
      });
    }
  }
}

for (const language of ["en-US", "ar-OM"]) {
  test(`approve scoped feed after review ${language}`, async ({ page }) => {
    const arabic = language === "ar-OM";
    await page.setViewportSize({ width: arabic ? 375 : 1200, height: 900 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions**",
      ["Permissions.Insight.Records.View", "Permissions.Insight.Records.Manage"]);
    let previews = 0;
    let saves = 0;
    await page.route("**/api/v1/insight/records**", route => {
      if (route.request().method() === "GET")
        return route.fulfill({ json: { units: [{ id: "unit", name: "Muscat" }], items: [], feedEnabled: true } });
      const body = route.request().postDataJSON();
      expect(body).toMatchObject({ feed: true, code: "JUNE", version: 0, shared: false, unitId: "unit", intervalHours: 24 });
      expect(body.text).toBeUndefined();
      if (!body.approval) {
        previews++;
        return route.fulfill({ json: { approval: "digest", mapping: { M: "Muscat" },
          data: { sourceRows: 2, totalBaisa: 1250, groups: [{ count: 2, baisa: 1250, name: "Muscat" }] } } });
      }
      expect(body.approval).toBe("digest");
      saves++;
      return route.fulfill({ json: { id: "report", code: "JUNE", version: 1 } });
    });
    await page.goto("/insight?culture=" + language);
    const panel = page.locator("details").filter({ hasText: arabic ? "مصدر المبيعات للقراءة فقط" : "Read-only sales feed" });
    await panel.locator("summary").press("Enter");
    await panel.locator("[name=code]").fill("JUNE");
    await panel.locator("[name=unitId]").selectOption("unit");
    await panel.locator("[name=from]").fill("2026-06-01");
    await panel.locator("[name=until]").fill("2026-07-01");
    await panel.locator("[name=intervalHours]").selectOption("24");
    await panel.locator("[type=submit]").click();
    const approval = panel.getByRole("button", { name: arabic ? "اعتماد الربط والتشغيل" : "Approve mapping and run" });
    await expect(approval).toBeVisible();
    await expect(panel.getByRole("listitem")).toContainText("Muscat");
    expect(saves).toBe(0);
    await panel.locator("[name=until]").fill("2026-06-30");
    await expect(approval).toHaveCount(0);
    await panel.locator("[type=submit]").click();
    await approval.press("Enter");
    await expect.poll(() => saves).toBe(1);
    expect(previews).toBe(2);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  });
}
