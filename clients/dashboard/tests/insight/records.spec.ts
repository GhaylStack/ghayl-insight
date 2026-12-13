import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
import { installShellMocks } from "../helpers/shell-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";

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
