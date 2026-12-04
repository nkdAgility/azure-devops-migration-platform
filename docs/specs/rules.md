---
kind: rules
system: all
prefix: ALL
---

# Cross-system rules

### R-ALL-001: Credentials are environment references, never values

Configuration names a credential as a `$ENV:NAME` token, which only the agent resolves through bound options; tokens never appear as literals in source or committed config, or as CLI arguments.

- **Why:** the config payload travels through the control plane into the package, so it must hold the token name, not the secret.
- **Applies to:** system:agent, system:connectors, system:cli, system:control-plane
- **Checked by:** `test:EndpointAuthenticationOptionsTests.Serialize_DoesNotIncludeResolvedAccessToken`, `test:EndpointAuthenticationOptionsTests.ResolvedAccessToken_HasJsonIgnoreAttribute`, `script:.github/workflows/governance.yml`, review
- **Source:** ADR-0008, ADR-0031
- **Forbidden:** `Environment.GetEnvironmentVariable` for credentials in modules or connectors.

### R-ALL-002: Logs and errors carry no secrets

Tokens and passwords are never logged; errors returned to the API or CLI omit internal paths, connection strings and tokens; services log through the logger, never the console.

- **Why:** logs and errors leave the process.
- **Applies to:** system:agent, system:connectors, system:control-plane, system:cli
- **Checked by:** review

### R-ALL-003: Customer data is classified before it is logged

Code that logs field values, project names, organisation URLs, display names or attachment paths does so inside `DataClassificationScope.Begin(DataClassification.Customer)`; metric dimensions and span tags carry only low-cardinality system values.

- **Why:** the export filter drops Customer-scoped logs before Azure Monitor, and covers logs only.
- **Applies to:** system:agent, system:connectors, system:control-plane
- **Checked by:** `test:DataClassificationLogProcessorTests.OnEnd_CustomerClassifiedLog_IsFiltered`, `test:DataClassificationScopeTests.Begin_SetsCurrentToClassification`, review
- **Source:** ADR-0005, ADR-0006
- **See:** R-CP-004

### R-ALL-004: Export uses read-only source credentials

Export needs only read access to the source; write credentials are used only against the import target.

- **Why:** least privilege on the customer's source.
- **Applies to:** system:connectors, system:agent
- **Checked by:** review
- **See:** R-CON-001

### R-ALL-005: Customer data stays in the operator's package

Customer data is written only to the package at the URI the agent resolves from the job's config payload with `JobPackageUriResolver`; it is never copied to service storage, apart from the diagnostics stream in R-CP-004.

- **Why:** the operator controls where customer data lives.
- **Applies to:** system:agent, system:control-plane, system:cli
- **Checked by:** review
- **Source:** ADR-0005
- **See:** R-CON-002

### R-ALL-006: Metric names follow platform.<domain>.<phase>.<measure>

Every metric name starts with `platform.` and is declared in a `WellKnown*MetricNames` class such as `WellKnownControlPlaneMetricNames`.

- **Why:** one queryable namespace across agents and the control plane.
- **Applies to:** system:agent, system:control-plane
- **Checked by:** review
- **Source:** ADR-0011

### R-ALL-007: The TFS agent stays outside the .NET 10 graph

No .NET 10 project references `DevOpsMigrationPlatform.TfsMigrationAgent`, and neither the CLI nor the TFS agent is an AppHost resource; agent hosts compose the agent, connector and storage projects they run, and no project reference is circular.

- **Why:** a net481 process cannot load into a net10 one, so it is spawned only by `AgentLifecycleService`.
- **Applies to:** `src/**/*.csproj`, `src/DevOpsMigrationPlatform.AppHost/**`
- **Checked by:** `test:StorageBoundaryArchitectureTests.TfsObjectModelModule_HasNoProjectReferenceToStorageFileSystem` (storage only), review
- **Source:** ADR-0007, ADR-0018, ADR-0022
- **Forbidden:** circular project references.

### R-ALL-008: Processes start only through the canonical launchers

The CLI starts the control plane through `LocalStackHost` or `ChildProcessHost`, `AgentLifecycleService` starts local agents, and the CLI never invokes the AppHost.

- **Why:** one launch path per topology keeps standalone runs free of Aspire.
- **Applies to:** system:cli, system:control-plane, system:platform
- **Checked by:** review
- **Source:** ADR-0017

### R-ALL-009: .NET 10 hosts take health and telemetry from ServiceDefaults

Every .NET 10 host calls `AddServiceDefaults` with its service name, taking OpenTelemetry, health checks and resilience from it, and adds no health or metrics endpoint of its own.

- **Why:** one health and observability configuration for every service.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/Program.cs`, `src/DevOpsMigrationPlatform.ControlPlaneHost/Program.cs`
- **Checked by:** review
- **Source:** ADR-0006, ADR-0017

### R-ALL-010: Shared contracts live in the Abstractions projects

A type used by more than one system, module or connector is defined in `DevOpsMigrationPlatform.Abstractions`, `.Abstractions.Agent`, `.Abstractions.ControlPlane` or `.Abstractions.Storage`, which hold only interfaces, records and DTOs.

- **Why:** shared ownership must be visible, and these projects multi-target.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**`
- **Checked by:** `test:AbstractionsPortArchitectureTests.WorkerEventWriterPort_IsDefinedInAbstractionsAgent` (partial); review
- **Source:** ADR-0023, ADR-0031

### R-ALL-011: Every run goes CLI to control plane to agent

The CLI builds a `Job` with its `Kind` and `ConfigPayload` and submits it to the control plane over HTTP; agents lease it, and the TUI only views jobs.

- **Why:** one execution path keeps leasing and telemetry in one place.
- **Applies to:** system:cli, system:control-plane, system:agent
- **Checked by:** review
- **Source:** ADR-0009, ADR-0015
- **Forbidden:** module execution, cursor writes or package writes in CLI or TUI code.

### R-ALL-012: Services receive dependencies by constructor injection

Every service, orchestrator and module receives its dependencies through its constructor, and each service group is registered by one `Add*Services` extension method.

- **Why:** explicit dependencies keep composition testable.
- **Applies to:** `src/**`
- **Checked by:** review
- **Forbidden:** service-locator calls, static mutable state, `new` of a registered service in production code.

### R-ALL-013: Runtime configuration is bound through IOptions

Services read configuration only as `IOptions<T>` or `IOptionsSnapshot<T>` of sealed options classes with `init` properties and a `SectionName`, registered with `AddSchemaEntry<T>()`.

- **Why:** one binding path keeps `migration.schema.json` generated and validated.
- **Applies to:** `src/**`
- **Checked by:** review
- **Source:** ADR-0008, ADR-0028
- **Forbidden:** raw `IConfiguration` or `Environment.GetEnvironmentVariable` reads in services or modules; branching on the environment name outside a host's startup code.

### R-ALL-014: Async code awaits and forwards cancellation

Production code awaits tasks end to end and forwards every `CancellationToken` to the calls it makes.

- **Why:** blocking waits deadlock hosts, and a dropped token stops shutdown.
- **Applies to:** `src/**`
- **Checked by:** review
- **Forbidden:** `.Result` and `.Wait()` on a `Task` or `ValueTask`.

### R-ALL-015: Breaking config or package schema changes carry an upgrader

A breaking change to configuration or package schema increments its version and ships an upgrader, or a load-time rejection with a rewrite recipe.

- **Why:** packages and configs outlive the binary that wrote them.
- **Applies to:** system:package, system:platform
- **Checked by:** review
- **Source:** ADR-0028

### R-ALL-016: Every C# file starts with the SPDX header

Each `.cs` file begins with `// SPDX-License-Identifier: AGPL-3.0-only` and `// Copyright (c) Naked Agility Limited`.

- **Why:** every file carries its licence.
- **Applies to:** `src/**/*.cs`, `tests/**/*.cs`
- **Checked by:** build:SA1633

### R-ALL-017: Runtime guards exist only at net481 crash boundaries

Runtime-specific behaviour sits behind shared interfaces with target-specific implementations, and a guard appears only to prevent a crash at a genuine net481/net10 boundary.

- **Why:** guards that skip behaviour hide missing features.
- **Applies to:** system:agent, system:connectors
- **Checked by:** `test:Net481GuardedTypesContractTests.Type_IsAvailable_ForNet481Build` (partial); review
- **Source:** ADR-0018
- **See:** R-CON-010
- **Forbidden:** null-service, enablement or fail-fast guards; DI that hides a net481 implementation; orchestration branching on target framework.

### R-ALL-018: Type names carry their taxonomy role

Interfaces are named `I<Domain><Role>` and implementations `<Domain><Role>`, where Role is a lexicon role term.

- **Why:** names show ownership and purpose at first read.
- **Applies to:** `src/**`
- **Checked by:** `test:ToolTaxonomyArchitectureTests.WorkItemsModule_ContainsNoTypeNamedTool` (partial); review
- **Source:** ADR-0026, ADR-0029, ADR-0030

### R-ALL-019: A new concern declares its seam before code

The spec or plan for a new concern names its seam owner, public surface, adapter responsibilities and forbidden parallel entry points.

- **Why:** seam ownership is cheapest to settle before code exists.
- **Applies to:** `specs/**`
- **Checked by:** skill:nkda-engineering-practice:check-plan-against-architecture
- **Source:** ADR-0017
- **See:** R-CON-006

### R-ALL-020: Models and DTOs are immutable

Model and DTO types use records, `init` properties or constructor assignment.

- **Why:** immutable data keeps resume and replay deterministic.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**`
- **Checked by:** review

### R-ALL-021: Type names spell AzureDevOps

Type names use `AzureDevOps`, never `Ado` or `ADO`.

- **Why:** one spelling keeps search and naming consistent.
- **Applies to:** `src/**`
- **Checked by:** review

### R-ALL-022: Exceptions are never swallowed

A caught exception is rethrown, translated at a seam, or logged with structured failure context and surfaced as a failure.

- **Why:** a silent catch is silent data loss.
- **Applies to:** `src/**`
- **Checked by:** review

### R-ALL-023: Multi-targeted contracts are tested on both frameworks

A contract in a `net481;net10.0` project has tests that run on both target frameworks.

- **Why:** net481 parity is real only when it is exercised.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**`, `src/DevOpsMigrationPlatform.Infrastructure.Agent/**`
- **Checked by:** `test:Net481GuardedTypesContractTests.Type_IsAvailable_ForNet481Build` (partial)
- **Source:** ADR-0018
