# Live System Testing Guide

Audience: Contributors.

Use this guide when a behaviour must be proven against a real Azure DevOps environment and lower test layers are not enough.

## When to test against a real system

Real-system tests are the last layer in the hierarchy. Use them only to prove:

- a real Azure DevOps or TFS connector behaviour
- a real authentication or permission boundary
- a real service-side contract that the Simulated connector cannot model credibly

Do not reach for a real system when unit, feature or simulated system tests can prove the behaviour.

## End-to-end runs: `proof.ps1`

ADMP has no end-to-end live tests of its own. Real-system runs go through the shared scenarios:

```powershell
pwsh -NoProfile -File .specify/memory/proof.ps1 [-Only <scenario>[,<scenario>]] [-Item <n>]
```

What it does:

1. Loads the harness with `scripts/Use-E2EScenarios.ps1`: the `AzureDevOpsMigration.E2EScenarios` module, pinned at 0.2.0 and installed from GitHub Packages (built from [nkdAgility/azure-devops-migration-e2e-scenarios](https://github.com/nkdAgility/azure-devops-migration-e2e-scenarios)). Locally it uses your GitHub CLI login, which needs `read:packages` (`gh auth refresh -h github.com -s read:packages`); in GitHub Actions it uses the workflow's `GITHUB_TOKEN`.
2. Lists the scenarios ADMP can run (`Get-E2EScenario -Adapter admp`). `-Only` limits the run to named ones.
3. Requires a clean checkout, then publishes the CLI, control plane and agent from it to a folder under `%TEMP%` (or uses `AMTE2E_BUILD_OUTPUT` if set).
4. Runs the scenarios with `Invoke-E2EScenario -Adapter admp`, then records the proof against the commit that was built.

Each scenario leases a scratch project pair from a pool (`amte2e-pool-NN` in `nkdagility-adomt-source` and `nkdagility-adomt-target`), seeds the source, migrates with this build, asserts the target, and gives the pair back. The harness never creates or deletes projects.

### Authentication

Sign in with `az login` as an identity with access to both organisations; the harness uses the Entra token. Alternatively set `AMT_TEST_PAT`. No token is stored in the repository.

### Adding a scenario

New scenarios are added in the e2e-scenarios repository, never in ADMP: `scenarios/<name>/seed.ps1`, `assert.ps1` and `config.admp.json`. To try a scenario or harness change before it is published, clone that repository and set `AMTE2E_SCENARIOS_PATH` to the clone; `Use-E2EScenarios.ps1` then loads the module from it.

## Remaining live tests in ADMP

Only three live tests remain: the identity-adapter tests in `tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/Identity/AzureDevOpsIdentityAdapterSystemTests.cs`. They run against `nkdagility-adomt-target` and read an Entra token from `LIVE_RUN_TOKEN`, or from `az` when it is not set. CI's "System Test (Live)" step sets `LIVE_RUN_TOKEN`.

Rules for them:

- Tag them with their canonical family and category `[TestCategory]` tags.
- Do not commit `[Ignore]` or `Assert.Inconclusive()` as environment gating; run or exclude the category from the command line or workflow.
- Assert observable output, not just the absence of exceptions.

## Test environment infrastructure (`infra/test-env`)

The test identity is defined as code in [`infra/test-env`](../infra/test-env/). No PAT or client secret is stored: an Entra access token for Azure DevOps is used wherever a PAT would be.

- `main.bicep` references the Entra app shared with Azure DevOps Migration Tools (`adomt-integration-tests`, resource group `rg-adomt-integration-tests`) and only adds GitHub OIDC federated credentials for this repository. The app and its rights in the `nkdagility-adomt-*` organisations are owned by the Migration Tools repository.
- `Setup-TestEnvironment.ps1` is idempotent. It deploys the Bicep, confirms the service principal's organisation access, and configures the GitHub environments (`integration-tests`, and `integration-tests-forks` with required reviewers) and the repository variables `AZURE_TEST_CLIENT_ID`, `AZURE_TEST_TENANT_ID`, `ADO_TEST_SOURCE_COLLECTION` and `ADO_TEST_TARGET_COLLECTION`.

Maintainers, once, signed in with `az login` and `gh auth login` as an admin:

```powershell
./infra/test-env/Setup-TestEnvironment.ps1 -SourceOrg nkdagility-adomt-source -TargetOrg nkdagility-adomt-target -Reviewers MrHinsh
```

Contributors, to check that your own `az login` reaches both organisations (nothing in Entra or GitHub changes):

```powershell
./infra/test-env/Setup-TestEnvironment.ps1 -LocalOnly -SourceOrg nkdagility-adomt-source -TargetOrg nkdagility-adomt-target
```

## Troubleshooting

1. Run `az login` again: Entra tokens expire after about an hour.
2. Confirm your identity can reach both organisations (`Setup-TestEnvironment.ps1 -LocalOnly`).
3. If the harness will not install, check your GitHub CLI login has `read:packages`.
4. For ADMP-side failures, inspect the diagnostics under `.output/workingtests/{TestMethodName}/.otel-diagnostics/`, as described in [testing-guide.md](testing-guide.md).

## Related documents

- [testing-guide.md](testing-guide.md)
- [contributor-guide.md](contributor-guide.md)
- [security-and-data-sovereignty.md](security-and-data-sovereignty.md)
- [connector-development-guide.md](connector-development-guide.md)
