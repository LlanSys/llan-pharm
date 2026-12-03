# LlanPharm Clone Setup Record

Date: 29 November 2026

Historical record. The owner subsequently completed initialization. The [current clone record](../development/llanpharm-clone-record.md) supersedes the pending status below.

## Completed

- Fresh clone created at E:\Projects\LlanPharm from https://github.com/LlanSys/starter-template.git.
- Source commit: 484a4c7372abb09d2ba41d6103e8479ae2d1f8ff.
- Source commit title: feat(ops): provision Azure KYC evidence storage (#38).
- Checked that the destination did not exist before cloning.
- Checked that the clone and its Git directory are ordinary directories at the expected paths.
- Reviewed canonical agent instructions, setup, rename and database-provider guidance.
- Completed rename preview with product LlanPharm, namespace LP, PostgreSQL and fresh Git history.
- Confirmed that the working tree remains clean and origin still points to the template.
- Preserved the original planning workspace and its documentation outputs.

## Initialization awaiting approval

The following command was previewed but not applied:

```powershell
Set-Location E:\Projects\LlanPharm
.\scripts\rename-template.ps1 -NewName LlanPharm -NamespacePrefix LP -DatabaseProvider PostgreSql -ResetGitHistory -Confirm:$false
```

This changes project and namespace identities, removes the SQL Server provider from the clone, regenerates host UserSecretsId values, allocates independent local ports, and replaces only the fresh clone's template Git metadata with a new main repository and initial commit. It does not delete or alter the original documentation workspace or E:\Repos\StarterTemplate. No new downstream remote has been specified.

Automatic approval review rejected this action because the request explicitly authorized cloning but did not explicitly authorize these configuration changes and Git-history reset. No alternate execution of the rejected mutation was attempted.

## Work after initialization

1. Copy the planning Markdown sources, diagram, document builder and review artifacts into the renamed clone.
2. Record the original template commit and product configuration in the downstream release record.
3. Review host identity, Data Protection name, ports, Compose project and volumes, provider defaults, deployment switches and repository identity.
4. Restore dependencies and tools and build both hosts; run package policy, unit and architecture checks.
5. Record provider integration, database, browser, real payment, fiscal and deployment checks separately.
6. Leave the template origin disconnected after history reset until the intended LlanPharm remote is supplied.

The template currently selects .NET 10 and pins dependency policy, EF tooling, CI and container images to that baseline. This clone task has not performed a major runtime upgrade. The latest-runtime compatibility decision remains explicit in DEC 16 rather than being reported as verified.

## Current boundaries

No initialization mutation, documentation import into the clone, dependency restore, application build, test run, database migration, provider configuration or deployment has occurred yet. Documentation is kept outside the clean clone so the template reset preflight can still succeed after approval.
