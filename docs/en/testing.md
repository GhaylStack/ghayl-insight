# Testing

Run these checks against a single commit with Docker available for the integration fixture.

## Focused checks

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

The final two commands run inside the dashboard directory. The Playwright suite intercepts HTTP calls. To test real persistence, run the integration suite and repeat the workflow in [the local application](quickstart.md).

## Manual acceptance

1. Use the three rows in the user guide. Confirm the draft is excluded and posted revenue totals OMR 1.750.
2. Sign in as another tenant. Confirm the first record cannot be read. Repeat the write without the required grant and check for denial.
3. Reload after server restart. Check Arabic RTL and English, light and dark themes, narrow screens and keyboard focus.

For evidence record the commit, run URL, test output and any skipped checks. This guide specifies commands and expected behavior. Verify outcomes in [GitHub Actions](https://github.com/GhaylStack/ghayl-insight/actions).

## Live dashboard acceptance

Use only a disposable local installation with DbMigrator applied and seeded, the API at `http://127.0.0.1:5030`, and the dashboard at `http://localhost:5174` configured for that API. For Vite set `VITE_API_BASE_URL` to the API origin. Keep development mail local. Install the dashboard lockfile and Chromium. Provide the local root password through the environment variable `INSIGHT_TEST_ROOT_PASSWORD` and set `INSIGHT_DISPOSABLE=yes` for this process. Never commit credentials.

Run `node scripts/verify-insight-live.cjs`. This creates a tenant and unit, signs in through Chromium in English and Arabic, saves two reports, reloads, filters Muscat and verifies the CSV. Both reports must total 1,750 baisa. The final measurement covers 30 sequential list requests on this local installation. Keep load testing separate. Dispose of the isolated test resources after review.
