# Live System Testing Guide

Audience: Contributors.

Use this guide when a behaviour must be proven against a real Azure DevOps or TFS environment and lower test layers are insufficient.

## When To Use Live Tests

Live system tests are the last layer in the hierarchy.

Use them only when you need to prove one of these:

- a real Azure DevOps or TFS connector behaviour
- a real authentication or permission boundary
- a real service-side contract that Simulated cannot model credibly

Do not add a live test for logic that can be proven with unit, feature, or simulated system coverage.

## Repository Rules

- Tag live Azure DevOps tests with `[TestCategory("SystemTest")]`.
- Some suites may also use `[TestCategory("SystemTest_Live")]` as an additional marker.
- Do not commit `[Ignore]` or `Assert.Inconclusive()` as environment gating.
- Gate live tests at the runner or workflow level instead of self-skipping inside the test body.

## Local Setup

Live tests need no organisation or project settings. Each test creates its own `adpe2e-<run-id>-src` and `adpe2e-<run-id>-tgt` projects in `nkdagility-adomt-source` and `nkdagility-adomt-target`, seeds them, checks the result and deletes them (see [Per-run projects](#per-run-projects-the-liverun-harness)).

1. Sign in with your own Entra identity: `az login`. The tests ask `az` for a fresh Azure DevOps token themselves; you never handle a PAT.
2. Optionally name the run after the issue you are working on, so its projects are easy to recognise:

```powershell
$env:LIVE_RUN_ID = "<issue>-m-<you>-" + (Get-Date -AsUTC -Format yyyyMMddHHmm)
dotnet test --filter "TestCategory=SystemTest_Live" --logger "console;verbosity=detailed"
```

| Variable | Purpose | Set by |
| --- | --- | --- |
| `LIVE_RUN_TOKEN` | Entra access token, used wherever a PAT would be | CI (OIDC). Locally the tests fall back to `az login`. |
| `LIVE_RUN_ID` | Run id prefix (`<issue>-<invocation-id>`) | CI (`ci-<run_id>-<attempt>`). Optional locally. |
## Token Guidance

- Never commit tokens to source control.
- Use environment variables or the repository’s supported `$ENV:VARIABLE_NAME` config resolution.
- Prefer minimum required scopes.
- Prefer shorter-lived tokens and rotation.

For Azure DevOps read-oriented test coverage, typical minimum scopes include:

- Project and Team: Read
- Work Items: Read
- Build: Read when build-related behaviour is under test
- Release: Read when release-related behaviour is under test

## CI And Workflow Gating

Live tests should be turned on by workflow conditions and environment availability, not by committed self-skipping test bodies.

The repository's `main.yml` signs in with `azure/login` (GitHub OIDC, shared test app), takes an Azure DevOps token with `az account get-access-token`, masks it, and passes it to the live step as `LIVE_RUN_TOKEN` together with a unique `LIVE_RUN_ID`. No secret is stored.
## Test Environment Infrastructure (`infra/test-env`)

The live-test identity is defined as code in [`infra/test-env`](../infra/test-env/). No PAT or client secret is stored anywhere: an Entra access token for Azure DevOps (resource `499b84ac-1321-427f-aa17-267ca6975798`) is accepted wherever the tests expect a PAT.

- `main.bicep` references the Entra app **shared with Azure DevOps Migration Tools** (`uniqueName: adomt-integration-tests`, resource group `rg-adomt-integration-tests`) as `existing`. It only adds GitHub OIDC federated credentials named `github-platform-<environment>` for this repository, so neither repository's deployment overwrites the other's. The app and its Project Collection Administrator rights in the `nkdagility-adomt-*` orgs are owned by the Migration Tools repository's `infra/test-env`.
- `bicepconfig.json` enables the Microsoft Graph Bicep extension.
- `Setup-TestEnvironment.ps1` is idempotent. It deploys the Bicep, confirms the service principal's org access, and configures the GitHub environments (`integration-tests`, plus `integration-tests-forks` with required reviewers) and the repository variables `AZURE_TEST_CLIENT_ID`, `AZURE_TEST_TENANT_ID`, `ADO_TEST_SOURCE_COLLECTION` and `ADO_TEST_TARGET_COLLECTION`. Live tests need no organisation variable: every run creates its own projects.

**CI (maintainers).** Run once, signed in with `az login` and `gh auth login` as an admin:

```powershell
./infra/test-env/Setup-TestEnvironment.ps1 -SourceOrg nkdagility-adomt-source -TargetOrg nkdagility-adomt-target -Reviewers MrHinsh
```

The workflow then signs in with `azure/login` (OIDC) inside the `integration-tests` environment and passes the resulting token to the tests as `LIVE_RUN_TOKEN`.

**Local (contributors).** Use your own Entra sign-in; nothing in Entra or GitHub is changed:

```powershell
./infra/test-env/Setup-TestEnvironment.ps1 -LocalOnly -SourceOrg nkdagility-adomt-source -TargetOrg nkdagility-adomt-target
```

It checks that your `az login` reaches both orgs. The tests then take a fresh token from `az login` for every run.

## Authoring Live Tests

When adding a new live test:

1. Prove first that lower layers cannot cover the behaviour adequately.
2. Tag it with the correct live category.
3. Assert observable output, not just absence of exceptions.
4. Keep credentials outside the test body.
5. Clean up any created resources when the behaviour is not naturally idempotent.

Avoid this pattern in committed code:

- checking environment variables inside the test and calling `Assert.Inconclusive()`
- marking tests with `[Ignore]` to simulate environment gating

Instead, run or exclude the live category deliberately from the command line or workflow.

## Per-run projects: the `LiveRun` harness

Every live test uses `LiveRun` (`tests/DevOpsMigrationPlatform.CLI.Migration.Tests/TestUtilities/LiveRun/`), not shared projects. A run:

1. Gets an Entra token, from `LIVE_RUN_TOKEN` (CI, through OIDC) or from your own `az login`. It never uses a stored PAT.
2. Creates `adpe2e-<run-id>-src` in `nkdagility-adomt-source` and `adpe2e-<run-id>-tgt` in `nkdagility-adomt-target`. The run id comes from `LIVE_RUN_ID` (`<issue>-<invocation-id>`) or is generated as a manual id.
3. Seeds the source (`SeedWorkItemsAsync`) and writes `state.local.json` to the run's storage folder.
4. Copies the scenario with every endpoint rewritten (`PrepareScenario`). It refuses any copy that still names the shared environment or another run's projects.
5. Checks the counts and a field-by-field sample of at least 3 items (`AssertTargetAsync`).
6. On dispose, deletes only its own `adpe2e-<run-id>-*` projects. `AssertCleanedUpAsync` then proves none is still live. Azure DevOps Services does not allow hard deletes (`VS800076`), so deleted projects stay in the recycle bin until the service purges them after 28 days. Run ids are never reused, so names never collide.

```csharp
await using var run = await LiveRun.StartAsync(nameof(MyTest));
await run.SeedWorkItemsAsync(count: 3, area: "Team A");
var result = await run.RunScenarioAsync(nameof(MyTest), "scenarios/SystemTest-Live-Migrate-AzureDevOps-Complete.json", TimeSpan.FromMinutes(8));
Assert.AreEqual(0, result.ExitCode);
Assert.IsTrue((await run.AssertTargetAsync()).Passed);
```

Checked-in live scenarios name their endpoints with placeholders only: `$ENV:SOURCE_ORG_URL`, `$ENV:SOURCE_PAT`, `$ENV:TARGET_ORG_URL`, `$ENV:TARGET_PAT`, and the project names `SourceProject` and `TargetProject` (also inside paths and mappings). The harness replaces every one of them in the run's copy. Never put a real organisation or a fixed project in a scenario.

## Troubleshooting Live Tests

If a live test fails:

1. Confirm `az login` is current (`az account get-access-token --resource 499b84ac-1321-427f-aa17-267ca6975798`) or, in CI, that the OIDC sign-in step ran.
2. A failure that starts with **BLOCKED — live environment unavailable** names what was missing (token, or a project the run could not create).
3. Confirm the test identity can access the organisation or collection under test.
4. Check network restrictions, proxy rules, or firewall issues.
5. Inspect the repository test diagnostics under `.output/workingtests/{TestMethodName}/.otel-diagnostics/`.

If you need the exact control-plane payloads, reproduce with diagnostics enabled and inspect the `inbox/` subfolder described in [testing-guide.md](testing-guide.md).

## Related Documents

- [testing-guide.md](testing-guide.md)
- [contributor-guide.md](contributor-guide.md)
- [security-and-data-sovereignty.md](security-and-data-sovereignty.md)
- [connector-development-guide.md](connector-development-guide.md)
