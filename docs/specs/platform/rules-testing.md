---
kind: rules
system: platform
prefix: PLT
---

# Platform rules: tests and the live environment

### R-PLT-009: Every test carries a family tag and a category tag

Every test method and class carries its family tag (`CodeTest` or `SystemTest`) and one category tag from `UnitTests`, `DomainTests`, `IntegrationTests`, `SystemTest_Smoke`, `SystemTest_Simulated` and `SystemTest_Live`; no other category string is valid.

- **Why:** the build selects suites by category, so an untagged test never runs.
- **Applies to:** `tests/**/*Tests.cs`
- **Checked by:** `test:TestCategoryTaxonomyArchitectureTests.EveryTestMethod_CarriesParentFamilyAndSpecificCategory`, `test:TestCategoryTaxonomyArchitectureTests.AllTestCategoryStrings_AreCanonical`, `skill:tag-every-test`
- **See:** R-CON-008

### R-PLT-010: A test's category follows what it needs

Isolated with mocks is `UnitTests` (50 ms), the internal DSL is `DomainTests` (500 ms), in-process real infrastructure is `IntegrationTests` (30 s), Simulated end to end is `SystemTest_Simulated` (60 s), and live ADO or TFS is `SystemTest_Live` (300 s). A test over budget is fixed, not moved, and tests sit at the lowest level that can prove the behaviour.

- **Why:** fast levels give fast feedback; slow levels are a last resort.
- **Applies to:** `tests/**`
- **Checked by:** `skill:push-tests-to-faster-levels`
- **Forbidden:** a new live test without proof that a lower level cannot cover it; Integration, Simulated and Live tests outnumbering Unit and Domain tests.

### R-PLT-011: Only Martin designates smoke tests

`SystemTest_Smoke` (120 s) is added to a test only by Martin; agents list candidates in their report.

- **Why:** the smoke set is the pull-request critical path and its cost is a product decision.
- **Applies to:** `tests/**`
- **Checked by:** review

### R-PLT-012: Tests are MSTest on the internal DSL

Tests use MSTest, and behavioural tests use `DevOpsMigrationPlatform.Testing.Dsl` tagged `CodeTest` and `DomainTests`.

- **Why:** one framework and one DSL keep tests readable and runnable by one script.
- **Applies to:** `tests/**`
- **Checked by:** review
- **Forbidden:** xUnit, NUnit, Reqnroll packages, `.feature` files, `[Binding]`, `[Given]`, `[When]`, `[Then]`.
- **See:** R-CON-008

### R-PLT-013: Test names state condition and result

Test classes are named `<ClassName>Tests` and methods `<MethodName>_<Condition>_<ExpectedResult>`.

- **Why:** a failing name says what broke without opening the file.
- **Applies to:** `tests/**/*Tests.cs`
- **Checked by:** review

### R-PLT-014: New and touched tests use strict mocks

A test file that is new or touched creates every Moq mock with `MockBehavior.Strict` or uses a hand-written fake; unit tests never use the real filesystem store or live Azure DevOps.

- **Why:** a loose mock returns defaults silently, so a missing setup passes unnoticed.
- **Applies to:** `tests/**`
- **Checked by:** review

### R-PLT-015: Assertions prove side effects

Every test asserts behaviour: an export test checks that the package holds a non-empty file at the expected path through `IPackageAccess`, and an import test checks the Simulated target state it changed.

- **Why:** a test that cannot fail protects nothing.
- **Applies to:** `tests/**`
- **Checked by:** `skill:remove-tests-that-protect-nothing`
- **Forbidden:** `Assert.IsTrue(true)`, `count >= 0`, a lone `IsNotNull`, no assertion, `Thread.Sleep`, a catch-all without re-assert.

### R-PLT-016: Missing prerequisites fail the test

A test whose prerequisite is absent calls `Assert.Fail` naming it; the one exception is a live test for infrastructure absent from every CI environment, with an in-test comment, suite documentation and Martin's written approval.

- **Why:** a skip reads as green and hides a broken environment.
- **Applies to:** `tests/**`
- **Checked by:** review
- **Forbidden:** committed `[Ignore]`; `Assert.Inconclusive` outside the exception.

### R-PLT-017: Every test run is bounded

Each test has a timeout and each test session a ceiling, set in runsettings, and each CLI run started by a test runs in a kill-on-close job object.

- **Why:** a hanging run blocks CI and leaves processes behind.
- **Applies to:** `default.runsettings`, `tests/test-session.runsettings`, `tests/Directory.Build.props`
- **Checked by:** review

### R-PLT-018: Live runs touch only the listed organisations

Live runs touch only `https://dev.azure.com/nkdagility-adomt-source` and `https://dev.azure.com/nkdagility-adomt-target`, both shared with Migration Tools.

- **Why:** a fixed allow-list stops a run reaching a customer or personal organisation.
- **Applies to:** `tests/**`, `.specify/memory/proof.ps1`
- **Checked by:** review

### R-PLT-019: Live runs authenticate with an Entra token

Live runs pass an Entra ID access token for resource `499b84ac-1321-427f-aa17-267ca6975798` wherever a PAT goes, obtained through GitHub OIDC with the shared test app in CI and from `az login` locally.

- **Why:** no long-lived secret is stored anywhere.
- **Applies to:** `.github/workflows/main.yml`, `tests/**`
- **Checked by:** review

### R-PLT-020: The live token comes from the environment and stays in the process

Live tests read the token from `LIVE_RUN_TOKEN` in CI or from `az login` locally; the token is set only on the test process, masked in CI, fetched fresh per run and never written to a file, log, issue or report.

- **Why:** the token grants write access to the organisations.
- **Applies to:** `tests/**`, `.github/workflows/main.yml`
- **Checked by:** review

### R-PLT-021: Real-system migrations run through the shared harness

Real-system migrations run only through `.specify/memory/proof.ps1`, which runs the shared e2e scenarios from `nkdAgility/azure-devops-migration-e2e-scenarios` with the `admp` adapter; ADMP keeps no live scenario files and no fixed test projects of its own, and a new scenario is added in the shared repository.

- **Why:** one shared set of scenarios proves ADMP and Migration Tools against the same expectations.
- **Applies to:** `tests/**`, `scenarios/**`, `.specify/memory/proof.ps1`
- **Checked by:** review

### R-PLT-022: Live runs use leased pool projects only

ADMP never creates or deletes a project in the listed organisations; a live run uses pool projects (`amte2e-pool-NN`) only while the shared harness holds their lease, and gives them back.

- **Why:** two repositories share the organisations and the pool, and neither may disturb the other's runs.
- **Applies to:** `tests/**`, `.github/workflows/**`, `.specify/memory/proof.ps1`
- **Checked by:** review
- **Forbidden:** creating or deleting a project; touching a pool project without holding its lease.

### R-PLT-023: A live run passes only on verified target state

A live run passes when the job completes with no module in error, target counts match source after mapping, at least 3 seeded items match field by field (identities, paths, images, comments), and re-running creates no duplicates.

- **Why:** exit code 0 does not prove a correct migration.
- **Applies to:** `tests/**`
- **Checked by:** review
- **See:** R-CON-005

### R-PLT-024: Live runs check the environment first

Before a live run, each organisation is reached with the token and the run's projects are confirmed; a failure reports `BLOCKED — live environment unavailable` with the cause.

- **Why:** an environment fault is not a product failure.
- **Applies to:** `tests/**`
- **Checked by:** review
