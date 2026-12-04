---
kind: rules
system: agent
prefix: AGT
---

# Agent rules

### R-AGT-001: Two agent hosts split by runtime, not by phase

The net10 Migration Agent hosts the Azure DevOps Services and Simulated connectors; the net481 TFS Migration Agent hosts the TeamFoundationServer connector, registers the same Identities, Nodes, Teams and WorkItems modules, and handles Export, Import, Inventory and Dependencies jobs.

- **Why:** the TFS object model needs net481, while modules and phases stay identical across runtimes.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/**`, `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** `test:TeamMigrationOrchestratorContractTests.Type_IsAvailable_ForNet481Build`
- **Source:** ADR-0013, ADR-0018
- **See:** R-AGT-022

### R-AGT-002: The TFS agent registers no dependency capture

The TFS agent does not register `DependencyCapture`, and its plans hold no `capture.dependencies.*` tasks.

- **Why:** TFS sources do not support per-project dependency capture.
- **Applies to:** `src/DevOpsMigrationPlatform.TfsMigrationAgent/TfsMigrationAgentServiceExtensions.cs`
- **Checked by:** review
- **Source:** ADR-0018
- **See:** S-AGT-004

### R-AGT-003: Phase outputs are operator-readable files

Every phase writes its outputs as plain files in the package that an operator can inspect.

- **Why:** the package is the source of truth and must be auditable by hand.
- **Applies to:** system:agent
- **Checked by:** review
- **Source:** ADR-0001, ADR-0002
- **See:** R-PKG-003

### R-AGT-004: A module is a thin front for its orchestrator

A module resolves configuration and endpoints and delegates each phase to its orchestrator, which DI creates.

- **Why:** uniform thin modules keep workflow logic in one place per concern.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/*Module.cs`
- **Checked by:** `test:WorkItemsModuleArchitectureTests.WorkItemsModule_DoesNotInlineConstructWorkItemOrchestrator`
- **Forbidden:** entity loops, cursor progression, stage sequencing or `new` of an orchestrator in a module.
- **Source:** ADR-0017
- **See:** S-AGT-006, S-AGT-007

### R-AGT-005: An orchestrator owns one concern's workflow

Each concern has one orchestrator, declared in `Abstractions.Agent`, implemented as a sealed class in `Infrastructure.Agent` and registered in DI; it owns the entity loop, checkpointing, progress events and `IPlatformMetrics`, leaving capability logic to extensions and SDK calls to adapters.

- **Why:** one workflow owner per concern makes resume and telemetry consistent.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/*Orchestrator.cs`
- **Checked by:** `test:WorkItemsModuleArchitectureTests.WorkItemsModule_UsesSingleWorkItemsOrchestratorAbstraction`
- **Source:** ADR-0017
- **See:** S-AGT-007, R-CON-006

### R-AGT-006: Every layer carries both directions in one type

Modules, orchestrators, extensions and adapters each expose export and import in one contract, with the same phase shape on every connector.

- **Why:** connector differences belong in adapters and capabilities, not in contract shape.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions.Agent/**`
- **Checked by:** review
- **Forbidden:** export-only or import-only types; `#if` guards that remove phase methods.
- **Source:** ADR-0017, ADR-0018
- **See:** S-AGT-006, R-CON-010

### R-AGT-007: Modules are isolated from each other

A module references no other module's instance, options or connector services, and writes only its own module folder through package access.

- **Why:** isolation lets one module fail or change without touching another.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/**`
- **Checked by:** `test:ModuleIsolationTests.WorkItemsModule_SourceFile_DoesNotReferenceOtherModuleOptionsTypes`
- **Source:** ADR-0016, ADR-0017
- **See:** R-PKG-003, R-PKG-004

### R-AGT-008: Module options bind from their own section

Each module's options bind through `IOptions<T>` from `MigrationPlatform:Modules:{ModuleName}`, carry an `Enabled` flag and a unique static `SectionName`, and fail fast through `IValidateOptions<T>`.

- **Why:** one section per module keeps config discoverable and schema-generated.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**/*ModuleOptions.cs`
- **Checked by:** `test:ModuleIsolationTests.AllModuleOptions_SectionNames_AreUnique`, `test:WorkItemModuleExtensionsTests.RegisterWorkItemServices_InvalidWorkItemOptions_ThrowsOptionsValidationException`
- **Source:** ADR-0028
- **See:** S-AGT-010

### R-AGT-009: Modules declare their dependencies

Every module declares `DependsOn`, the plan builder orders tasks only from it, and modules that read identities depend on Identities.

- **Why:** explicit dependencies drive deterministic task order and skip propagation.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/*Module.cs`
- **Checked by:** `test:JobPlanOrchestratorTests.ImportAsync_WorkItemsDependsOnIdentities_WaitsForIdentities`
- **Source:** ADR-0010, ADR-0027
- **See:** S-AGT-002/G1

### R-AGT-010: An extension is one module-neutral capability

An extension implements `IModuleExtension` directly, covers one capability, keeps no state between entities and has a `Name` unique within its module.

- **Why:** neutral, single-purpose extensions can be bound to any module.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/Extensions/*.cs`
- **Checked by:** review
- **Source:** ADR-0017
- **See:** S-AGT-008

### R-AGT-011: An extension owns a separate domain object

An `IModuleExtension` handles a domain object with its own identity, leaves the core entity complete without it, and writes in its own operation.

- **Why:** intrinsic data inside an extension produces broken entities when it is off.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/Extensions/*.cs`
- **Checked by:** review
- **Source:** ADR-0019, ADR-0028
- **See:** S-AGT-008

### R-AGT-012: The orchestrator selects and orders its extensions

The orchestrator keeps the registered extensions whose `Module` matches and whose `IsEnabled` is true, sorts them by `Order`, and splits them by `SupportsExport` and `SupportsImport`; `Required` contract entries are intrinsic and have no enable switch.

- **Why:** one selection rule makes the extension run order deterministic.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/*Orchestrator.cs`
- **Checked by:** review
- **Source:** ADR-0017, ADR-0028
- **See:** S-AGT-008, S-AGT-010

### R-AGT-013: WorkItems import runs in three marked stages

WorkItems import assembles startup policy, then runs node readiness, then dispatches revisions in deterministic order, emitting the stage markers `StartupPolicy`, `NodeReadiness` and `RevisionDispatch`.

- **Why:** fixed stage boundaries make import progress and resume visible.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/WorkItemResolution/WorkItemsOrchestrator.cs`
- **Checked by:** review
- **Source:** ADR-0019
- **See:** S-AGT-007

### R-AGT-014: Resolution strategy selection fails closed

An explicit resolution strategy the active connector does not support raises an error; `NullResolutionStrategy` is used only when the connector resolves through the ID map alone.

- **Why:** a silent fallback would import duplicates.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/WorkItemResolution/**`
- **Checked by:** `test:SimulatedResolutionStrategyFactoryTests.CreateAsync_WhenStrategyIsExplicit_ThrowsInvalidOperationException`
- **Source:** ADR-0017
- **See:** S-AGT-007

### R-AGT-015: Extensions gate adapter calls on connector capability

An extension calls `IConnectorCapabilityProvider.Has(...)` before using its adapter and returns Skipped when the capability is absent.

- **Why:** the capability flag, not a null adapter, is the one guard for connector gaps.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/Extensions/*.cs`
- **Checked by:** `test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport`
- **Source:** ADR-0024
- **See:** S-CNX-002

### R-AGT-016: An extension owns its options and enablement

Each extension binds its own distinct `IOptions<T>`, and its parameterless `IsEnabled` answers purely from that object.

- **Why:** adding an extension never edits a central config class.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/Extensions/*.cs`
- **Checked by:** review
- **Forbidden:** an extension reading a shared module-wide options object.
- **Source:** ADR-0017
- **See:** S-AGT-008

### R-AGT-017: Extensions propagate cancellation

An extension rethrows `OperationCanceledException`.

- **Why:** swallowed cancellation leaves a job running after the operator stops it.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/Extensions/*.cs`
- **Checked by:** review
- **Source:** ADR-0003
- **See:** S-AGT-008

### R-AGT-018: A tool is a run-wide singleton service

A tool is one DI singleton configured once under `MigrationPlatform:Tools:{Tool}`; it may perform I/O and hold run-wide derived state, and is safe for concurrent use.

- **Why:** tools provide one shared service, extensions extend behaviour.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Tools/**`
- **Checked by:** `test:ToolTaxonomyArchitectureTests.WorkItemsModule_ContainsNoTypeNamedTool`
- **Forbidden:** per-consumer state, per-consumer config, or a tool in an extension list.
- **Source:** ADR-0026
- **See:** S-AGT-009

### R-AGT-019: Module config uses Selection, Data and Processing

A module's config has the three aspects Selection, Data and Processing; Processing entries describe runtime behaviour, never package data.

- **Why:** one anatomy keeps every module's config shape predictable.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**/*Options.cs`, `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/*Module.cs`
- **Checked by:** review
- **Forbidden:** a new `Extensions` config aspect.
- **Source:** ADR-0028
- **See:** S-AGT-010

### R-AGT-020: Prepare reads the package and the target, never the source

A module's Prepare reads the package and queries the target, writes `prepare-report.json` under its module folder for each project, and is idempotent.

- **Why:** an operator reviews readiness and reruns Prepare after fixes without touching the source.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/*Orchestrator.cs`, `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/WorkItemResolution/WorkItemsOrchestrator.cs`
- **Checked by:** review
- **Forbidden:** source-system calls in Prepare; edits to operator-owned mapping files.
- **Source:** ADR-0001, ADR-0027
- **See:** S-AGT-011

### R-AGT-021: Identities are resolved only through the identity seams

Modules and extensions translate identities only through `IIdentityTranslationTool`, which reads what `IIdentityMappingService` prepared.

- **Why:** one identity path keeps mapping consistent across modules.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**`
- **Checked by:** review
- **Source:** ADR-0017, ADR-0026
- **See:** S-AGT-013, S-AGT-014

### R-AGT-022: Modules register through their DI extension method

Each module registers through its `Add{Module}Module` method, with the module as transient `IModule`, and both agent hosts call it.

- **Why:** one registration path keeps both agents and the test harness identical.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/*ServiceCollectionExtensions.cs`
- **Checked by:** review
- **Forbidden:** static mutable state in a module.
- **Source:** ADR-0017
- **See:** R-AGT-001

### R-AGT-023: An empty export or import logs a warning

A module phase or analyser that completes with zero items emits a `Warning` log.

- **Why:** silent zero-count runs hide misconfiguration.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/*Orchestrator.cs`, `src/DevOpsMigrationPlatform.Infrastructure.Agent/Analysis/**`
- **Checked by:** `test:DependencyAnalyserTests.AnalyseAsync_LogsWarningWhenNoDependencyRows`
- **Source:** ADR-0017

### R-AGT-024: Analysers run after their dependencies and touch no endpoint

An analyser runs after the captures it depends on complete, and reads and writes only package artefacts.

- **Why:** analysis must be reproducible from the package alone.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Analysis/**`
- **Checked by:** review
- **Forbidden:** an analyser calling a source or target system.
- **Source:** ADR-0001, ADR-0014
- **See:** S-AGT-006/G3

### R-AGT-025: Blocking errors propagate to the plan executor

Modules, orchestrators and connectors let a blocking exception propagate instead of catching it.

- **Why:** a swallowed error leaves a half-written target with no record.
- **Applies to:** system:agent, system:connectors
- **Checked by:** `test:QueueCommandTests.Queue_Import_ADO_Fixture_FieldMissing_WritesErrorsJson`
- **Forbidden:** catch-and-return or log-only handling of a blocking error; a module writing its own errors file.
- **Source:** ADR-0010
- **See:** R-AGT-026

### R-AGT-026: The plan executor records task failures

`JobPlanOrchestrator` catches every non-cancellation task exception, writes `.migration/errors.json`, marks the task `Failed` and skips its dependants.

- **Why:** one writer avoids races and gives operators one place to look.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Context/JobPlanOrchestrator.cs`
- **Checked by:** `test:QueueCommandTests.Queue_Import_ADO_Fixture_FieldMissing_WritesErrorsJson`
- **Source:** ADR-0010
- **See:** S-AGT-001/G4

### R-AGT-027: Package log sinks never block the migration

The package logger and progress sink buffer through a bounded channel that drops the oldest records when full, and never throw when the package is unavailable.

- **Why:** a slow or failed store must never slow or stop migration work.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Telemetry/**`
- **Checked by:** `test:PackageDiagnosticsSinkTests.PackageLoggerProvider_PackageStoreUnavailable_DoesNotThrow`
- **Source:** ADR-0006

### R-AGT-028: Modules pass endpoint options through untouched

Modules hand the job's source and target options to connector factories as given.

- **Why:** connector details stay in connector assemblies.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/**`
- **Checked by:** review
- **Forbidden:** a module reading a connector-specific field (URL, project, credentials) from job endpoints.
- **Source:** ADR-0013
