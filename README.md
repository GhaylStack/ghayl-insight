# Ghayl Insight

[العربية](README.ar.md) · [GitHub](https://github.com/GhaylStack/ghayl-insight) · [Actions](https://github.com/GhaylStack/ghayl-insight/actions)

An analyst can turn a reviewed sales extract into a saved regional breakdown of posted Omani rial revenue.

**Private development build** · Governed business analytics · `/insight`

## Run locally

Use the prepared checkout with the generated solution and migration. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- Dashboard default · `http://localhost:5174/insight` · Check the assigned port in Aspire.

Use a non-root tenant without impersonation. Assign the role permissions and live grants for one active organizational unit. Reports start private. Sharing grants read access only to authorized viewers of that unit.

`Permissions.Insight.Records.View` · `Permissions.Insight.Records.Manage`

## First check

Use the three rows in the user guide. Confirm the draft is excluded and posted revenue totals OMR 1.750.

Only posted OMR amounts in whole baisa count. Up to 1,000 rows, 64,000 input characters and 50 groups. Retain your original extract separately.

## Handbook

[Introduction](docs/en/introduction.md) · [Quick start](docs/en/quickstart.md) · [User guide](docs/en/product.md) · [Architecture](docs/en/architecture.md) · [Development](docs/en/development.md) · [Testing](docs/en/testing.md) · [Deployment](docs/en/deployment.md) · [Known limitations](docs/en/known-limitations.md) · [Roadmap](docs/en/roadmap.md)

Build the local handbook with `npm install --ignore-scripts` then `npm run docs:build`. Open `site/index.html`.

[Competitor research](docs/research/competitors.md) · [Verification status](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.
