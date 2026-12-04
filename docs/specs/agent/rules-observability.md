---
kind: rules
system: agent
prefix: AGT
---

# Agent rules: observability, hosting and module tests

### R-AGT-038: Every module operation has a span

Each module operation starts an `ActivitySource` span named `{operation}.{subject}` and tagged `module`.

- **Why:** traces are the deep-diagnosis channel.
- **Applies to:** system:agent
- **Checked by:** review
- **Source:** ADR-0006, ADR-0011

### R-AGT-039: Module operations record metrics through IPlatformMetrics

Module operations record attempt, completion, error, duration and in-flight through `IPlatformMetrics` methods.

- **Why:** aggregate counters feed dashboards and the CLI progress view.
- **Applies to:** system:agent
- **Checked by:** review
- **Source:** ADR-0011

### R-AGT-040: Module operations log at fixed levels

Module operations log Information at start and completion, Warning on skips or partial failure, and Error with the exception on failure.

- **Why:** a silent run is indistinguishable from a fake implementation.
- **Applies to:** system:agent
- **Checked by:** review
- **Source:** ADR-0006
- **See:** R-AGT-023

### R-AGT-041: Item-producing operations emit progress

They emit a `ProgressEvent` through an optional `IProgressSink` at start, per item or per batch of at most 50, and at completion; net10 agents leave `ProgressEvent.Metrics` null.

- **Why:** progress is the narrative channel the CLI streams.
- **Applies to:** system:agent
- **Checked by:** review
- **Source:** ADR-0006, ADR-0020
- **See:** S-CP-001

### R-AGT-042: Fetch and discovery report progress as a bare count

Callers of `IWorkItemFetchService.FetchAsync` and `IWorkItemDiscoveryService` pass a non-null `IProgress<int>` wired to their sink; only `InventoryService`, `CatalogService`, `TfsJobAgentWorker` and tests may pass null.

- **Why:** long fetches show movement without coupling infrastructure to the event model.
- **Applies to:** system:agent, system:connectors
- **Checked by:** review
- **Forbidden:** infrastructure taking `IProgressSink`.
- **Source:** ADR-0006

### R-AGT-043: Logger providers resolve dependencies lazily

An `ILoggerProvider` takes `IServiceProvider` and resolves `IHttpClientFactory`, `IPackageAccess` or any logger-dependent service on first use.

- **Why:** eager resolution during `Host.Build()` deadlocks silently.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Telemetry/**`
- **Checked by:** `test:DiCompositionTests.Build_FullMigrationAgentContainer_CompletesWithoutDeadlock`
- **Source:** ADR-0006

### R-AGT-044: Agents read the control plane address from configuration

Agents take the control plane base URL from `ControlPlane:BaseUrl`, falling back to `MigrationPlatform:Environment:ControlPlane:BaseUrl`, then to one shared standalone default.

- **Why:** the same agent binary runs standalone, under Aspire and hosted.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/**`, `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** review
- **Source:** ADR-0004
- **See:** S-CP-001, S-CP-003

### R-AGT-045: Every module has the required phase tests

Each module has tests that `ValidateAsync` passes a valid artefact and fails a missing field, `ExportAsync` writes its artefacts and cursor through `IPackageAccess`, `ImportAsync` reads one revision at a time and resolves identities through S-AGT-013 where it has any, and a re-run resumes from the cursor while a first run starts from the beginning.

- **Why:** the phase contract and resume guarantees hold for every module, not just the one last changed.
- **Applies to:** `tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/**`
- **Checked by:** review
- **Source:** ADR-0012, ADR-0016
- **See:** S-AGT-006, R-PLT-009