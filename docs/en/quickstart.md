# Quick start

Run the local stack and open the organization dashboard with a test tenant.

## Prerequisites

.NET SDK 11.0.101 · Node.js 26.14.0 · Docker (Linux) · Git

```sh
git clone https://github.com/GhaylStack/ghayl-insight.git
cd ghayl-insight
dotnet --version
node --version
docker info
```

Check for the generated solution `src/GhaylInsight.slnx` and the migration `InitialInsight`. If absent, use the prepared source revision from the Prepare foundation workflow before starting.

## Start one launcher

- Windows PowerShell · `.\run-local.cmd`
- Linux / macOS · `bash run-local.sh`

Open the Aspire dashboard URL printed in the terminal. Wait for DbMigrator to complete, then open the Dashboard and API links shown in Resources. Assigned ports take precedence over these defaults.

| Resource | Local example |
| --- | --- |
| Dashboard | `http://localhost:5174/insight` |
| Admin | `http://localhost:5173` |
| API (HTTPS) | `https://localhost:7030/api/v1/insight/records` |
| API (HTTP) | `http://localhost:5030/api/v1/insight/records` |

## Check access

Use a non-root tenant without impersonation. Assign the role permissions and live grants for one active organizational unit. Reports start private. Sharing grants read access only to authorized viewers of that unit.

`Permissions.Insight.Records.View` · `Permissions.Insight.Records.Manage`

Open the authenticated dashboard. A direct API browser visit can return 401 without an access token. For 403, review grants in the active tenant. If the schema is missing, check DbMigrator logs. Stop the launcher with Ctrl+C.

[User guide](product.md)
