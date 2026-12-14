// Local disposable development databases only. Creates a tenant and up to 20 reports.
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

async function api(path, scope, token, data, method = data ? "POST" : "GET") {
  const response = await fetch(base + path, {
    redirect: "error",
    method,
    headers: {
      tenant: scope, "Content-Type": "application/json",
      ...(token ? { Authorization: "Bearer " + token } : {}),
    },
    body: data ? JSON.stringify(data) : undefined,
  });
  if (!response.ok) throw Error(path + " HTTP " + response.status);
  const text = await response.text();
  if (!text) return null;
  return response.headers.get("content-type")?.includes("json") ? JSON.parse(text) : text;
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

async function login(browser, language, address) {
  const page = await browser.newPage({
    viewport: { width: language === "en-US" ? 1280 : 375, height: 900 }, acceptDownloads: true,
  });
  await page.route("**/*", route => {
    const origin = new URL(route.request().url()).origin;
    return [dashboard, new URL(base).origin].includes(origin) ? route.continue() : route.abort();
  });
  await page.goto(dashboard + "/login?culture=" + language);
  await page.fill("#tenant", tenant);
  await page.fill("#email", address);
  await page.fill("#password", password);
  await page.click("button[type=submit]");
  await page.waitForURL(url => !url.pathname.includes("login"));
  return page;
}

async function verify(browser, language, unit) {
  const page = await login(browser, language, email);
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
  assert.equal(await article.locator("input[name=from]").inputValue(), "2026-06-01");
  assert.equal(await article.locator("input[name=until]").inputValue(), "2026-07-01");
  const translations = require("../clients/dashboard/src/locales/" + language + "/common.json");
  await article.getByText(translations["product.unknown"]).waitFor();
  const region = article.locator("input[name=region]");
  await region.fill("Muscat");
  await region.press("Enter");
  await article.getByText("Dhofar").waitFor({ state: "hidden" });
  const wait = page.waitForEvent("download");
  await article.getByText(/CSV/).click();
  const csv = readFileSync(await (await wait).path(), "utf8");
  assert(csv.includes('Muscat",2,1250,1.250') && !csv.includes("Dhofar"));
  await article.getByRole("button").first().press("Enter");
  await form.locator("textarea").fill("bad");
  await form.locator("input[type=checkbox][required]").check();
  await form.locator("button[type=submit]").press("Enter");
  await article.getByRole("alert").waitFor();
  await article.getByText("Muscat", { exact: true }).first().waitFor();
  await form.locator("textarea").fill(rows + "\n2026-08-01,Sohar,posted,OMR,0");
  await form.locator("button[type=submit]").press("Enter");
  const history = article.locator("select");
  await history.locator('option[value="2"]').waitFor({ state: "attached" });
  await article.getByRole("alert").waitFor({ state: "hidden" });
  await article.locator("summary").press("Enter");
  assert.equal(await article.locator("details li").count(), 3);
  await history.selectOption("1");
  await article.getByText("Dhofar").waitFor();
  assert.equal(await article.getByText(/CSV/).count(), 0);
  await history.selectOption("2");
  await article.getByText(/CSV/).waitFor();
  await article.locator("input[name=from]").fill("2026-08-01");
  await article.locator("input[name=until]").fill("2026-09-01");
  await region.fill("Sohar");
  await region.press("Enter");
  await article.getByRole("rowheader", { name: "Sohar" }).waitFor();
  const zero = new Intl.NumberFormat(language, { style: "currency", currency: "OMR",
    minimumFractionDigits: 3, maximumFractionDigits: 3 }).format(0);
  assert.equal(await article.locator("strong bdi").first().textContent(), zero);
  await region.fill("absent");
  await region.press("Enter");
  await article.getByRole("table").waitFor({ state: "hidden" });
  await article.getByText(language === "ar-OM" ? /لا توجد/ : /No posted sales/).first().waitFor();
  await article.locator('button[type=reset]').press("Enter");
  await article.getByText("Dhofar").waitFor();
  console.log(language, "verified creation, CSV, failed refresh, retry, history, zero and empty period");
  await page.close();
}

const records = "/insight/records";

async function readerAccount(owner) {
  const name = "reader" + randomBytes(4).toString("hex");
  const address = name + "@example.com";
  const { userId } = await api("/identity/register", tenant, owner, {
    firstName: "Test", lastName: "Reader", userName: name, email: address, password, confirmPassword: password,
  });
  const path = "/identity/users/" + userId;
  await api(path + "/confirm-email", tenant, owner, {});
  const role = await api("/identity/roles", tenant, owner, { id: "", name: "InsightReader", description: "QA reader" });
  const permission = "Permissions.Insight.Records.View";
  await api("/identity/" + role.id + "/permissions", tenant, owner,
    { roleId: role.id, permissions: [permission] }, "PUT");
  const roles = await api(path + "/roles", tenant, owner);
  assert(roles.some(r => r.roleId === role.id));
  await api(path + "/roles", tenant, owner, {
    userId, userRoles: roles.map(r => r.roleId === role.id ? { ...r, enabled: true } : r),
  });
  const { accessToken } = await api("/identity/token/issue", tenant, null, { email: address, password });
  assert.equal((await api(records, tenant, accessToken)).items.length, 0);
  return { address, userId, permission, accessToken };
}

async function verifyReader(browser, language, owner, unit, reader) {
  const { address, userId, permission, accessToken } = reader;
  const report = (await api(records, tenant, owner)).items.find(r => r.code === "JUNE-" + language.toUpperCase());
  assert(report.owned && report.history.length > 0);
  const grants = "/organizations/units/" + unit + "/grants";
  const grant = await api(grants, tenant, owner, {
    id: unit, userId, permission, includeDescendants: false, validFromUtc: new Date(Date.now() - 60000).toISOString(),
  });
  const link = records + "?reportId=" + report.id;
  assert.equal((await api(link, tenant, accessToken)).items.length, 0);
  const share = { action: "share", code: report.code, unitId: unit, version: report.version, shared: true };
  await api(records, tenant, owner, share);
  const item = (await api(link, tenant, accessToken)).items[0];
  assert(!item.owned && !item.history.length && item.shared);
  assert.equal(item.data.totalBaisa, 1750);
  const detail = records + "/" + item.id;
  const query = "?revision=" + item.version + "&region=%20Muscat%20";
  const headers = { tenant, Authorization: "Bearer " + accessToken };
  const status = async (url, expected, post) => {
    const result = await fetch(base + url, {
      headers: { ...headers, "Content-Type": "application/json" }, redirect: "error",
      method: post ? "POST" : "GET", body: post ? JSON.stringify(post) : undefined,
    });
    assert.equal(result.status, expected, url + " returned " + result.status);
    await result.body?.cancel();
  };
  await status(records, 403, share);
  await status(detail + "?revision=1", 404);
  const selected = await api(detail + query, tenant, accessToken);
  assert.equal(selected.totalBaisa, 1250);
  assert.equal(selected.groups[0].count, 2);
  const page = await login(browser, language, address);
  const url = dashboard + "/insight?report=" + report.id + "&culture=" + language;
  await page.goto(url);
  const article = page.locator("article").filter({ hasText: item.code });
  await article.getByText("Dhofar").waitFor();
  assert.equal(await page.locator("html").getAttribute("dir"), language === "ar-OM" ? "rtl" : "ltr");
  assert.equal(await page.locator('input[name="code"],article select').count(), 0);
  const checkTiles = async (total, count) => {
    const values = await article.locator("strong bdi").allTextContents();
    const format = new Intl.NumberFormat(language, { style: "currency", currency: "OMR",
      minimumFractionDigits: 3, maximumFractionDigits: 3 });
    assert.deepEqual(values, [format.format(total), count.toLocaleString(language)]);
  };
  for (const theme of ["light", "dark"]) {
    await page.evaluate(mode => localStorage.setItem("GhaylInsight.theme", mode), theme);
    await page.reload();
    await article.getByText("Dhofar").waitFor();
    assert.equal(await page.locator("html").evaluate(el => el.classList.contains("dark")), theme === "dark");
    for (const width of [375, 768, 1280]) {
      await page.setViewportSize({ width, height: 900 });
      assert(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth));
      await checkTiles(1.75, 3);
      const field = article.locator("input[name=region]");
      await field.focus();
      await field.press("Tab");
      assert(await article.locator('button[type=submit]').evaluate(el => el === document.activeElement));
    }
  }
  const region = article.locator("input[name=region]");
  await region.fill(" Muscat ");
  await region.press("Enter");
  await article.getByText("Dhofar").waitFor({ state: "hidden" });
  await article.getByRole("table").waitFor();
  await checkTiles(1.25, 2);
  const download = page.waitForEvent("download");
  await article.getByText(/CSV/).click();
  const csv = readFileSync(await (await download).path(), "utf8");
  assert(csv.includes('Muscat",2,1250,1.250') && !csv.includes("Dhofar") && csv.includes(item.data.datasetVersion));
  await article.locator('button[type=reset]').click();
  await article.getByText("Dhofar").waitFor();
  await checkTiles(1.75, 3);
  await api(grants + "/" + grant + "/revoke", tenant, owner, {});
  await status(detail + query, 404);
  await status(detail + "/csv" + query, 404);
  assert.equal((await api(link, tenant, accessToken)).items.length, 0);
  let downloads = 0;
  page.on("download", () => downloads++);
  const denied = page.waitForResponse(r => r.url().includes("/csv?") && r.status() === 404);
  const isList = r => r.url().includes("/insight/records?") && r.status() === 200;
  // The denial triggers a list reauthorization. Read it before navigating so
  // a late response from the old page cannot satisfy the reload assertion.
  const reauthorized = page.waitForResponse(isList);
  await article.getByText(/CSV/).click();
  await denied;
  await article.waitFor({ state: "detached", timeout: 5000 });
  assert.equal((await (await reauthorized).json()).items.length, 0);
  const refreshed = page.waitForResponse(isList);
  await page.reload();
  assert.equal((await (await refreshed).json()).items.length, 0);
  await page.locator("section h1").waitFor();
  assert.equal(await page.locator("article,table").count(), 0);
  assert.equal(downloads, 0);
  await page.close();
  console.log(language, "verified reader totals, filters, CSV, denied write and history, revocation and reload");
}

async function load(owner, unit, reader) {
  const text = Array.from({ length: 1000 }, (_, i) =>
    "2026-06-" + String(1 + Math.floor(i / 50)).padStart(2, "0") +
    ",Area" + i % 50 + ",posted,OMR,1000000000").join("\n");
  const reports = [];
  for (let i = 0; i < 18; i++) {
    reports.push(await api(records, tenant, owner, {
      code: "LOAD-" + i, action: "save", unitId: unit, version: 0, shared: false, text,
      from: "2026-06-01", until: "2026-07-01", metric: "posted-omr-v1", dimension: "region",
    }));
  }
  const durations = [];
  const start = performance.now();
  await Promise.all(Array.from({ length: 4 }, async (_, worker) => {
    for (let i = 0; i < 12; i++) {
      const report = reports[(i * 4 + worker) % reports.length];
      const path = records + "/" + report.id;
      const filter = "?revision=" + report.version + "&region=Area0";
      const then = performance.now();
      switch ((worker + i) % 4) {
        case 0: {
          const { items } = await api(records, tenant, owner);
          assert.equal(items.length, 20);
          assert.equal(items.filter(r => r.data.totalBaisa === 1e12 && r.data.groups.length === 50).length, 18);
          break;
        }
        case 1: {
          const data = await api(path + filter, tenant, owner);
          assert.equal(data.groups.length, 1);
          assert.equal(data.totalBaisa, 20000000000);
          break;
        }
        case 2: {
          const csv = await api(path + "/csv" + filter, tenant, owner);
          assert(csv.includes('"Area0",20,20000000000,20000000.000') && !csv.includes("Area1"));
          break;
        }
        case 3:
          assert.equal((await api(records, tenant, reader.accessToken)).items.length, 0);
      }
      durations.push(performance.now() - then);
    }
  }));
  durations.sort((a, b) => a - b);
  console.log("4 workers, 48 mixed requests, p50/p95/max ms", ...[23, 45, 47].map(i => durations[i].toFixed(1)),
    "req/s", (48000 / (performance.now() - start)).toFixed(2));
}

async function main() {
  const { token, unit } = await provision();
  const browser = await chromium.launch();
  try {
    console.log("Chromium", browser.version());
    const reader = await readerAccount(token);
    for (const language of ["en-US", "ar-OM"]) {
      await verify(browser, language, unit);
      await verifyReader(browser, language, token, unit, reader);
    }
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
    if (process.env.INSIGHT_LOAD === "yes") await load(token, unit, reader);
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
