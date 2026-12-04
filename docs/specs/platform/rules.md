---
kind: rules
system: platform
prefix: PLT
---

# Platform rules: build, hosting and shared code

### R-PLT-001: One AppHost and one ServiceDefaults

The solution has exactly one Aspire AppHost and one ServiceDefaults project, and ServiceDefaults holds no domain logic.

- **Why:** one composition root for development and one set of observability defaults.
- **Applies to:** `src/DevOpsMigrationPlatform.AppHost/**`, `src/DevOpsMigrationPlatform.ServiceDefaults/**`
- **Checked by:** review
- **Source:** ADR-0017
- **See:** R-ALL-007, R-ALL-008, R-ALL-009

### R-PLT-002: build.ps1 is the single build and test entry point

Builds and suites run through `build.ps1` modes (`Build`, `Install`, `Test`, `DomainTest`, `IntegrationTest`, `CodeTest`, `SystemTest`, `SystemTest_Smoke`, `SystemTest_Simulated`, `SystemTest_Live`, `RunTest`), locally and in CI.

- **Why:** one entry point gives CI and developers identical runs.
- **Applies to:** `build.ps1`, `.github/workflows/main.yml`
- **Checked by:** `script:build.ps1`

### R-PLT-003: Every host is built and packaged by build.ps1

The CLI, the control-plane host, `MigrationAgent` and `TfsMigrationAgent` are each built and packaged by `build.ps1`.

- **Why:** a host outside the script is missing from the release.
- **Applies to:** `build.ps1`
- **Checked by:** review

### R-PLT-004: Warnings are errors

Every source and test project builds with `TreatWarningsAsErrors`.

- **Why:** a warning left in place hides the next one.
- **Applies to:** `src/Directory.Build.props`, `tests/Directory.Build.props`
- **Checked by:** `script:build.ps1`

### R-PLT-005: Dependencies are pinned and secrets are scanned

NuGet versions are set centrally and exactly in `Directory.Packages.props`, and CI scans every change for secrets.

- **Why:** a floating package changes the product without a commit.
- **Applies to:** `Directory.Packages.props`, `src/**/*.csproj`, `tests/**/*.csproj`, `.github/workflows/governance.yml`
- **Checked by:** `script:.github/workflows/governance.yml`
- **Forbidden:** floating or wildcard versions; versions set in a project file.

### R-PLT-006: Contract-surface changes carry an ADR

A pull request that changes `src/DevOpsMigrationPlatform.Abstractions*/` adds or updates an ADR under `docs/adr/` in the same change, unless the maintainer applies the `class-c-approved` label.

- **Why:** public contracts change only by recorded decision.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**`
- **Checked by:** `script:.github/workflows/governance.yml`
- **Source:** ADR-0031

### R-PLT-007: TFS Object Model code stays in net481 projects

TFS Object Model and COM interop code lives only in `DevOpsMigrationPlatform.TfsMigrationAgent` and `DevOpsMigrationPlatform.Infrastructure.TfsObjectModel`; shared projects they use multi-target `net481` and `net10.0`, and every other project targets net10.0 alone.

- **Why:** .NET 10 hosts cannot load the Object Model.
- **Applies to:** `src/**/*.csproj`
- **Checked by:** `build:DevOpsMigrationPlatform.TfsMigrationAgent`
- **Source:** ADR-0007, ADR-0018
- **See:** R-CON-010

### R-PLT-008: Metric names share one dotted namespace

Every agent metric name starts with `platform.`, uses dots for hierarchy and is unique.

- **Why:** one naming scheme keeps dashboards queryable.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions/Telemetry/**`
- **Checked by:** `test:WellKnownMetricNamesTests.AllConstants_StartWithPlatformPrefix`, `test:WellKnownMetricNamesTests.AllConstants_UseDotSeparatedHierarchy`, `test:WellKnownMetricNamesTests.AllConstants_DoNotUseUnderscoresAsHierarchySeparators`, `test:WellKnownMetricNamesTests.AllConstants_AreUnique`
- **Forbidden:** underscores as hierarchy separators.
- **Source:** ADR-0011
