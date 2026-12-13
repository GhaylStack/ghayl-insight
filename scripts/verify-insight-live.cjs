// Local disposable development databases only. Creates a tenant and two reports.
const { chromium } = require("../clients/dashboard/node_modules/playwright");
const { readFileSync } = require("node:fs");
const { randomBytes } = require("node:crypto");
const assert = require("node:assert/strict");

const base = "http://127.0.0.1:5030/api/v1";
const dashboard = "http://localhost:5174";
const tenant = "check-" + randomBytes(4).toString("hex");
const email = tenant + "@example.com";
const password = randomBytes(18).toString("hex") + "Aa1!";
const rows = [
  "2026-06-01,Muscat,posted,OMR,1000",
  "2026-06-02,Muscat,posted,OMR,250",
  "2026-06-03,Dhofar,posted,OMR,500",
  "2026-06-02,Muscat,draft,OMR,9000",
  "2026-07-01,Muscat,posted,OMR,400",
].join("\n");

async function api(path, scope, token, data) {
  const response = await fetch(base + path, {
    redirect: "error",
    method: data ? "POST" : "GET",
    headers: {
      tenant: scope, "Content-Type": "application/json",
      ...(token ? { Authorization: "Bearer " + token } : {}),
    },
    body: data ? JSON.stringify(data) : undefined,
  });
  if (!response.ok) throw Error(path + " HTTP " + response.status);
  const text = await response.text();
  return text ? JSON.parse(text) : null;
}

async function provision() {
  if (!process.env.INSIGHT_TEST_ROOT_PASSWORD || process.env.INSIGHT_DISPOSABLE !== "yes")
    throw Error("Set INSIGHT_DISPOSABLE=yes and INSIGHT_TEST_ROOT_PASSWORD on an isolated local test system.");
  const root = (await api("/identity/token/issue", "root", null, {
    email: "admin@root.com", password: process.env.INSIGHT_TEST_ROOT_PASSWORD,
  })).accessToken;
  await api("/tenants", "root", root, {
    id: tenant, name: "QA " + tenant, connectionString: null,
    adminEmail: email, adminPassword: password, issuer: tenant + ".issuer",
  });
  for (let i = 0; i < 90; i++) {
    const { status } = await api("/tenants/" + tenant + "/provisioning", "root", root);
    if (status === "Completed") {
      const token = (await api("/identity/token/issue", tenant, null, { email, password })).accessToken;
      const typeId = await api("/organizations/types", tenant, token, { name: "Branch" });
      const unit = await api("/organizations/units", tenant, token, { name: "Muscat", code: "QA", parentId: null, typeId });
      return { unit, token };
    }
    if (status === "Failed") throw Error("Tenant provisioning failed");
    await new Promise(resolve => setTimeout(resolve, 1000));
  }
  throw Error("Timed out provisioning tenant");
}

async function verify(browser, language, unit) {
  const page = await browser.newPage({
    viewport: { width: language === "en-US" ? 1280 : 375, height: 900 }, acceptDownloads: true,
  });
  await page.route("**/*", route => {
    const origin = new URL(route.request().url()).origin;
    return [dashboard, new URL(base).origin].includes(origin) ? route.continue() : route.abort();
  });
  await page.goto(dashboard + "/login?culture=" + language);
  await page.fill("#tenant", tenant);
  await page.fill("#email", email);
  await page.fill("#password", password);
  await page.click("button[type=submit]");
  await page.waitForURL(url => !url.pathname.includes("login"));
  await page.goto(dashboard + "/insight?culture=" + language);
  const form = page.locator("form").first();
  await form.locator("[name=unitId]").selectOption(unit);
  await form.locator("[name=code]").fill("JUNE-" + language);
  await form.locator("[name=from]").fill("2026-06-01");
  await form.locator("[name=until]").fill("2026-07-01");
  await form.locator("textarea").fill(rows);
  await form.locator("input[type=checkbox][required]").check();
  await form.locator("button[type=submit]").click();
  const article = page.locator("article").filter({ hasText: "JUNE-" + language.toUpperCase() });
  await article.getByRole("table").waitFor();
  await page.reload();
  await article.getByText("Dhofar").waitFor();
  const region = article.locator("input[name=region]");
  await region.fill("Muscat");
  await region.press("Enter");
  await article.getByText("Dhofar").waitFor({ state: "hidden" });
  const wait = page.waitForEvent("download");
  await article.getByText(/CSV/).click();
  const csv = readFileSync(await (await wait).path(), "utf8");
  assert(csv.includes('Muscat",2,1250,1.250') && !csv.includes("Dhofar"));
  console.log(language, "verified save, reload, filter and CSV");
  await page.close();
}

async function main() {
  const { token, unit } = await provision();
  const browser = await chromium.launch();
  try {
    for (const language of ["en-US", "ar-OM"]) await verify(browser, language, unit);
    const durations = [];
    for (let i = 0; i < 30; i++) {
      const start = performance.now();
      const { items } = await api("/insight/records", tenant, token);
      assert.equal(items.length, 2);
      for (const item of items) assert.equal(item.data.totalBaisa, 1750);
      durations.push(performance.now() - start);
    }
    durations.sort((a, b) => a - b);
    console.log("30 sequential list requests, p95 ms", durations[28].toFixed(1));
  } finally {
    await browser.close();
  }
}

main().catch(error => {
  // Never print Playwright call logs, request bodies or credentials.
  console.error(error.name, error.message.split("\n")[0].replaceAll(password, "***")
    .replaceAll(process.env.INSIGHT_TEST_ROOT_PASSWORD || "unused", "***"));
  process.exitCode = 1;
});
