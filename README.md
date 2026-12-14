<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-insight/index.en.html"><img src="branding/showcase/cover.svg" width="100%" alt="Ghayl Insight — Governed business analytics"></a>
</p>

<p align="center"><strong>See which sales count toward regional revenue.</strong><br>
An analyst can turn a reviewed sales extract into a saved regional breakdown of posted Omani rial revenue.</p>

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-insight/index.en.html#example"><strong>Try the interactive demo →</strong></a> ·
  <a href="https://github.com/GhaylStack/ghayl-insight/archive/refs/heads/preview.zip"><strong>Download source ZIP</strong></a> ·
  <a href="https://ghaylstack.github.io/ghayl-insight/docs/en/quickstart/"><strong>Run locally →</strong></a>
</p>

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-insight/index.en.html#modules">Features</a> ·
  <a href="https://ghaylstack.github.io/ghayl-insight/index.en.html#case">Decision exercise</a> ·
  <a href="https://ghaylstack.github.io/ghayl-insight/index.en.html#architecture">Architecture</a> ·
  <a href="https://ghaylstack.github.io/ghayl-insight/docs/en/">Developer handbook</a> ·
  <a href="START-HERE.md">Offline setup</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-insight/actions/workflows/ci.yml"><img alt="Product CI · Pull requests" src="https://github.com/GhaylStack/ghayl-insight/actions/workflows/ci.yml/badge.svg?event=pull_request"></a>
</p>

<p align="center"><strong>English</strong> · <a href="README.ar.md">العربية</a> · <a href="RELEASE-CHECKLIST.md">Release checklist</a></p>

## Explore Ghayl Insight

[![Ghayl Insight · Governed business analytics](site/showcase/en.webp)](https://ghaylstack.github.io/ghayl-insight/index.en.html#tour)

<p align="center">
  <a href="site/showcase/en.webp">English</a> ·
  <a href="site/showcase/ar.webp">العربية</a> ·
  <a href="docs/en/architecture.md">Architecture</a>
</p>

Use **Admin** for tenant settings and **Dashboard** for daily work. Open `/insight` after signing in.

### Try it in your browser

[Open the example](https://ghaylstack.github.io/ghayl-insight/index.en.html). Switch the unit from revenue to posted rows. See why a region with higher sales can have the same number of entries. Reset to start again. The sample uses fictional data and needs no account.

### First task after local setup

Use the three rows in the user guide. Confirm the draft is excluded and posted revenue totals OMR 1.750.

## What you can do

| Capability | What to try |
| --- | --- |
| Reporting period | Use Muscat calendar dates with an exclusive end date |
| Sales | Exclude drafts and total posted sales in whole baisa |
| Breakdown | Review regional sums and transaction counts |
| Refresh | Keep the report code while creating a new revision |
| Visibility | Share a private snapshot with authorized unit viewers |

[User guide](docs/en/product.md) · [Current limits](docs/en/known-limitations.md) · [Roadmap](docs/en/roadmap.md)

### From sales rows to a regional report

Only posted OMR amounts in whole baisa count. Up to 1,000 rows, 64,000 input characters and 50 groups. Retain your original extract separately.

![From sales rows to a regional report · Period · Input · Revenue · Regions · Sharing](branding/showcase/request.svg)

## Architecture

![Admin, Dashboard and optional Mobile connect to the ASP.NET Core API](branding/showcase/system.svg)

Both web applications use an ASP.NET Core 11 API with tenant isolation and permission checks. PostgreSQL stores application data, Valkey provides caching, and RustFS stores files. Aspire coordinates local development.

[Explore the architecture](docs/en/architecture.md)

## Get started · Ghayl Insight

### 1. Prepare your workspace

Extract the [source ZIP](https://github.com/GhaylStack/ghayl-insight/archive/refs/heads/preview.zip) into a short path. Open `site/index.en.html` for the offline demo. To start the full application, use an isolated development environment. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers.

Start Docker first. Back up persistent data and keys before upgrading.

### 2. Check and run the source checkout

From the repository root in PowerShell, run the preflight, then start Aspire.

~~~powershell
.\run-local.cmd -CheckOnly
if ($LASTEXITCODE) { throw "Preflight" }
.\run-local.cmd
~~~

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- Dashboard default · `http://localhost:5174/insight` · Check the assigned port in Aspire.

### 3. Set up access

Use a non-root tenant without impersonation. Assign the role permissions and live grants for one active organizational unit. Reports start private. Sharing grants read access only to authorized viewers of that unit.

`Permissions.Insight.Records.View` · `Permissions.Insight.Records.Manage`

## Release quality

[GitHub Actions](https://github.com/GhaylStack/ghayl-insight/actions) · [Acceptance criteria](docs/ACCEPTANCE.md) · [Test evidence](docs/TEST-EVIDENCE.md) · [Release checklist](RELEASE-CHECKLIST.md)

Before deployment, review the [known limitations](KNOWN-LIMITATIONS.md) and the [HTTPS deployment guide](docs/DEPLOY-HTTPS.md). Validate secrets, backups and recovery on the target system.

## Documentation and community

| I want to… | Go to |
| --- | --- |
| Start or troubleshoot | [Introduction](docs/en/introduction.md) · [Quick start](https://ghaylstack.github.io/ghayl-insight/docs/en/quickstart/) · [Windows guide](docs/WINDOWS-LOCAL.md) |
| Use the app | [User guide](docs/en/product.md) · [Online handbook](https://ghaylstack.github.io/ghayl-insight/docs/en/) |
| Develop and test | [Development](docs/en/development.md) · [Testing](docs/en/testing.md) |
| Deploy and recover | [Deployment](docs/en/deployment.md) · [Progress](PROGRESS.md) |
| Report a problem | [Issues](https://github.com/GhaylStack/ghayl-insight/issues) · [Security](SECURITY.md) |

Build the local handbook with `npm ci --ignore-scripts` then `npm run docs:build`. Open `site/index.en.html`.

[Competitor research](docs/research/competitors.md) · [Verification status](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[MIT license](LICENSE) · [NOTICE](NOTICE) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.
