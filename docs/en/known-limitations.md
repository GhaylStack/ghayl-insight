# Known limitations

Only posted OMR amounts in whole baisa count. Up to 1,000 rows, 64,000 input characters and 50 groups. Retain your original extract separately.

## Access boundary

Use a non-root tenant without impersonation. Assign the role permissions and live grants for one active organizational unit. Reports start private. Sharing grants read access only to authorized viewers of that unit.

A normalized record code is unique per owner within the tenant. The API returns paged lists. Inspect all pages before concluding a code is missing.

## Deployment decision

The browser tests use simulated HTTP responses. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)
