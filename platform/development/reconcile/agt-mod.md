# Reconcile: AGENT runtime (AGT) and MODULES (MOD)

Worktree: `D:\source\repos\azure-devops-migration-platform\.claude\worktrees\228-adopt-nkda-speckit-670a9b` (HEAD).
Paths in evidence are relative to that root. `IA` = `src/DevOpsMigrationPlatform.Infrastructure.Agent`, `AA` = `src/DevOpsMigrationPlatform.Abstractions.Agent`, `T-IA` = `tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests`.
Verdicts: K keep, C correct, X change the code, D drop, M merge.

## 1. Coverage

| Source (.agents/) | Statements | K | C | X | D | M |
|---|---|---|---|---|---|---|
| 10-contracts/specs/execution-contract.md | 48 | 17 | 9 | 4 | 3 | 15 |
| 10-contracts/specs/orchestrator-contract.md | 22 | 2 | 3 | 0 | 2 | 15 |
| 10-contracts/specs/runtime-context-contract.md | 5 | 2 | 1 | 0 | 0 | 2 |
| 10-contracts/specs/task-execution-contract.md | 7 | 1 | 2 | 0 | 0 | 4 |
| 10-contracts/specs/task-plan-contract.md | 5 | 3 | 0 | 0 | 0 | 2 |
| 10-contracts/specs/module-anatomy-contract.md | 9 | 4 | 1 | 1 | 1 | 2 |
| 20-guardrails/domains/module-rules.md | 62 | 8 | 15 | 2 | 12 | 25 |
| 30-context/domains/module-model.md | 27 | 3 | 4 | 0 | 4 | 16 |
| 30-context/domains/orchestrator-model.md | 20 | 0 | 0 | 0 | 2 | 18 |
| 30-context/domains/pipeline-phases.md | 16 | 3 | 5 | 0 | 3 | 5 |
| 30-context/architecture/agent-task-execution.md | 8 | 0 | 1 | 0 | 2 | 5 |
| 30-context/architecture/execution-model.md | 12 | 0 | 3 | 0 | 1 | 8 |
| 30-context/architecture/module-anatomy.md | 1 | 0 | 0 | 0 | 1 | 0 |
| 30-context/architecture/readme.md | 21 | 2 | 3 | 0 | 3 | 13 |
| **Total** | **263** | **45** | **47** | **7** | **34** | **130** |

Counts are per statement as tabulated in section 2 (table rows that bundle near-identical lines count each line once).

## 2. Statement table

### execution-contract.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 15 | `IModule : ICapture` exposes Capture/Export/Prepare/Import/Validate | K | `AA/Modules/IModule.cs:23,76-85`; `AA/Modules/ICapture.cs:39` | S-MOD-001 |
| 16 | `ICapture` = `Name` + `CaptureAsync` | K | `AA/Modules/ICapture.cs:19-40` | S-MOD-001 |
| 17 | `IAnalyser` post-inventory analysis writing artefacts | K | `AA/Analysis/IAnalyser.cs:11` | S-MOD-001 |
| 23-29 | Orchestrator table incl. `IWorkItemsImportOrchestrator` | C | type absent; `AA/Modules/IWorkItemsOrchestrator.cs:16` owns all five phases; also missing `IWorkItemExportOrchestrator(Factory)` `AA/Export/*.cs` | S-MOD-002 |
| 35 | `IModuleExtension` single extension contract, member list | K | `AA/IModuleExtension.cs:34-81` | S-MOD-003 |
| 36 | `IExtensionContext` members | K | `AA/IExtensionContext.cs:24-42` | S-MOD-003 |
| 38-41 | No `I{Domain}Extension`; same extension bindable to many modules | M | dup of rule 18 | R-MOD-008 |
| 47 | `ITeamBoardAdapter` | K | `AA/Teams/ITeamBoardAdapter.cs:14` | S-MOD-004 (CNX consumer) |
| 48 | `IIdentityAdapter` | K | `AA/Identity/IIdentityAdapter.cs:21` | S-MOD-004 |
| 54-55 | `INodeTranslationTool`, `IIdentityTranslationTool` | K | `AA/Tools/INodeTranslationTool.cs:10`, `AA/Tools/IIdentityTranslationTool.cs:18` | S-MOD-005 |
| 61 | `ConnectorCapability` = None, BoardConfig=1, Taskboard=2, Backlogs=4 | C | `AA/ConnectorCapability.cs`: None=0, BoardColumns..WorkItemComments bit flags (1<<0..1<<10), BoardConfig/TeamCapabilities composites; no `Taskboard` value | S-MOD-004 |
| 62 | `IConnectorCapabilityProvider.Has`, registered by every connector incl. TFS `None` | K | `AA/IConnectorCapabilityProvider.cs:18`; fail-closed default `IA/Modules/ModuleServiceCollectionExtensions.cs:103-105` | S-MOD-004 |
| 70 | One type, both directions, every layer | M | ADR-0017 one-seam; dup orch-contract 8/10, exec-model 21 | R-MOD-003 |
| 71 | Symmetric Export/Import pair; no `#if` phase guards on contracts | M | dup orch 8-9; R-CON (constitution 10, net481 never guarded away) | R-MOD-003 |
| 72 | Telemetry O-1..O-4 at every layer | M | observability guardrail owner | R-ALL (observability) |
| 76 | Modules thin, no entity loops/checkpoint | K | `T-IA/Modules/WorkItemsModuleArchitectureTests.cs:57` | R-MOD-001 |
| 77-81 | Module builds extension list with Default/Mandatory/Optional tiers, filters, sorts | X | no tier concept in code (no `Mandatory` in src); list built in orchestrator `IA/Modules/TeamsOrchestrator.cs:84-90`, WorkItemsOrchestrator receives all `IModuleExtension` `IA/Modules/ModuleServiceCollectionExtensions.cs:161` | R-MOD-009 (as-built) + work item W1 |
| 79 | Disabling mandatory extension = fail-closed config error | X | not implemented | W1 |
| 82 | Module config under `MigrationPlatform.Modules.{ModuleName}`, `IOptions<T>` | C | separator is `:`: `AA/Modules/NodesModuleOptions.cs:25`, `src/DevOpsMigrationPlatform.Abstractions/Options/WorkItemsModuleOptions.cs:19` | R-MOD-005 |
| 83 | Module failure must not crash other modules | C | proven at task level: `T-IA/Context/JobPlanOrchestratorTests.cs:679` | B-AGT-005 |
| 84 | Modules no direct FS; `IPackageAccess` | M | | R-PKG-003 |
| 88 | One orchestrator per concern, not split by phase | K | `T-IA/Modules/WorkItemsModuleArchitectureTests.cs:35` | R-MOD-002 |
| 89 | Orchestrators own loop/checkpoint/metrics/progress; no capability logic/SDK | K | `IA/Modules/TeamsOrchestrator.cs` delegates to extensions; review | R-MOD-002 |
| 90 | No alternate orchestration entrypoint | M | constitution 6 | R-CON (one seam) |
| 91 | WorkItems import: startup policy -> node readiness -> revision dispatch, stage markers | K | `IA/WorkItems/WorkItemResolution/WorkItemsOrchestrator.cs:515-520` | R-MOD-010 |
| 92 | Resolution strategy fail-closed; `NullResolutionStrategy` only for idmap-only | K | `IA/WorkItems/WorkItemResolution/NullResolutionStrategy.cs:19`; `SimulatedResolutionStrategyFactoryTests` | R-MOD-011 |
| 96 | One extension = one capability | K | review | R-MOD-008 |
| 97 | Check `Has(...)` before adapter; absence -> Skipped; no null-guard | K | `IA/Teams/Extensions/BoardConfigTeamExtension.cs:94-104`; test `BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport` | R-MOD-012 |
| 98 | `IsEnabled` parameterless, pure, from extension's own options, never module-wide options | X | Teams extensions read `TeamsModuleOptions.Data`: `IA/Teams/Extensions/TeamCapacityTeamExtension.cs:47,53,65`, `TeamIterationsTeamExtension.cs:52,60`, `TeamMembersTeamExtension.cs:50,58` | R-MOD-013 + W2 |
| 99 | Each extension owns its own distinct `IOptions<T>` | X | same as 98 | R-MOD-013 + W2 |
| 100 | Extension module-neutral, implements `IModuleExtension` directly | K | all extensions `: IModuleExtension` (`IA/Teams/Extensions/*.cs:27-33`) | R-MOD-008 |
| 101 | Extensions cache no state between entities | K | review | R-MOD-008 |
| 102 | `OperationCanceledException` propagates | K | `IA/Teams/Extensions/TeamAreaPathsTeamExtension.cs:143-145` (catch, rethrow) | R-MOD-014 |
| 103 | Extension `Name` unique within module | K | review | R-MOD-008 |
| 107-111 | Adapter rules 22-26 (both directions, SDK only, TFS omits, Get* empty, Update* throws) | M | connector-owned | R-CNX (adapter rules) |
| 115 | Tool = run-wide singleton, central config at `MigrationPlatform.Tools.*` | C | separator `:`; `src/DevOpsMigrationPlatform.Abstractions/Options/NodeTranslationOptions.cs:19`; `IA/Modules/ModuleServiceCollectionExtensions.cs:88` (TryAddSingleton) | R-MOD-015 |
| 116 | Tool may do I/O; no per-consumer state; concurrency-safe | C | history text ("rescinded") removed; `AA/Tools/IIdentityTranslationTool.cs:54` (persists unresolved) | R-MOD-015 |
| 117 | Tools are not extensions; consumed via DI | K | `T-IA/Architecture/ToolTaxonomyArchitectureTests.cs:22` | R-MOD-015 |
| 121-122 | PackageAccess rules 30-31 | M | | R-PKG-003, R-CON (Source->Files->Target) |
| 130-144 | Violation conditions list (15 bullets) | M | each restates a rule above | R-MOD-001..015, R-PKG-003 |
| 128 | "violation requiring correction before merge" | D | every rule blocks (format: no severity) | - |
| 3-5, 148-156 | Pointers/Related | D | Q1 bare IDs only; Q11 | - |

### orchestrator-contract.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 3-7 | DRAFT banner | D | history; Q6/Q11 | - |
| 13 | Canonical runtime chain Module -> Orchestrator(s) -> Package+Adapter(s)+Strategy(s) | C | as built chain also has extensions: `TeamsOrchestrator.cs:84-90`; merge with exec-model 10 | S-MOD-002 |
| 17-24 | Contract surface list | C | all exist (`AA/...` grep); `IWorkItemsOrchestrator` replaces Import variant; but no `IExtension` layer; omits `IJobPlanOrchestrator` (that is AGT) | S-MOD-002 |
| 28 | Orchestrators own sequencing/composition only | M | | R-MOD-002 |
| 29 | Consume seams, never reimplement engines | M | constitution 6 | R-CON (one seam) |
| 30 | No adapter SDK mechanics | M | | R-MOD-002 |
| 31 | Package via `IPackageAccess` | M | | R-PKG-003 |
| 32 | Progress observable via ProgressEvent/JobMetrics/OTel | M | | R-ALL (observability) |
| 33 | Preserve Source->Files->Target, streaming, deterministic order, cursor resume | M | constitution 1/4/5 | R-CON |
| 34 | No alternate runtime entrypoints | M | | R-CON (one seam) |
| 35 | Symmetric five-phase shape | K | `AA/Modules/IWorkItemsOrchestrator.cs:19-23` | R-MOD-003 |
| 36 | No compile-time phase guards | M | | R-MOD-003 |
| 37 | Connector differences in adapters/capabilities, not split abstractions | M | | R-MOD-003 |
| 38 | WorkItems import sequencing | M | | R-MOD-010 |
| 39 | Resolution strategy fail-closed | M | | R-MOD-011 |
| 41-47 | Responsibility split table | M | | R-MOD-001/002, R-CNX |
| 49-64 | Sequence diagram | K | architecture prose (system architecture.md, no rule) | docs/specs/modules/architecture.md |

### runtime-context-contract.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 7-12 | Surface: loader, 3 accessors, `AgentJobContext`, `PackageConfigNotFoundException` | C | `PackageMigrationConfigLoader` is `internal`, seam is `IPackageMigrationConfigLoader` (`src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/PackageMigrationConfigLoader.cs:25`); `AgentJobContext : IAgentJobContext` (`IA/Context/AgentJobContext.cs:16`) | S-AGT-003 |
| 16 | Config payload materialised to package config before module execution | K | test `PackageMigrationConfigLoaderTests.LoadAsync_WhenPackageBoundaryAvailable_ReadsViaPackageBoundary` | S-AGT-003/G1 |
| 17 | Accessors set before execution, cleared at job end | K | `IA/ModulePipelineWorkerBase.cs:225,278-279`; tests `CurrentRuntimeContextAccessorsTests.*`, `JobAgentWorkerDispatchTests.OnJobAsync_WhenMigrationExecutionThrows_ClearsCurrentPackageConfigAccessor` | B-AGT-007 |
| 18 | Missing package config fails fast | M | proven | B-AGT-008 |
| 22-41 | Sequence diagram | M | | docs/specs/agent/architecture.md |

### task-execution-contract.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 7-9 | Surface `JobPlanExecutor`, `IJobPlanExecutor`, `JobTaskStatus` | C | no such types; it is `IJobPlanOrchestrator` `AA/Context/IJobPlanOrchestrator.cs:27`, impl `IA/Context/JobPlanOrchestrator.cs:37`; `JobTaskStatus` `src/DevOpsMigrationPlatform.Abstractions/ControlPlaneApi/JobTaskStatus.cs:9` | S-AGT-001 |
| 13 | Execute tiers in order, persist transitions | M | proven | B-AGT-001 |
| 14-15 | DependsOn enforced; Completed satisfies, Skipped/Failed block | M | proven | B-AGT-002, B-AGT-003 |
| 16 | Skip cascades | M | proven | B-AGT-002 |
| 17 | Running reset to Pending on recovery | M | proven | B-AGT-004 |
| 29 | Diagram calls `ExecuteExportPhaseAsync/ExecuteImportPhaseAsync` | C | methods are `DispatchTasksAsync`, `ExportAsync`, `ImportAsync` `AA/Context/IJobPlanOrchestrator.cs:49,63,76` | docs/specs/agent/architecture.md |
| 21-38 | Rest of diagram | K | | docs/specs/agent/architecture.md |

### task-plan-contract.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 7-10 | Surface builder, `JobTaskList`, `JobTask` | K | `AA/Context/IJobExecutionPlanBuilder.cs:19,52` | S-AGT-002 |
| 14 | Plan from job kind, enabled modules, dependency graph | M | proven `JobExecutionPlanBuilderTests.BuildPlanAsync_DisabledModule_DoesNotCreateTask`, `JobExecutionPlanBuilderDependsOnTests` | B-AGT-006 |
| 15 | Persist/reuse compatible `plan.json` | M | proven | B-AGT-006 |
| 16 | Flat rows and phase summaries | K | `JobExecutionPlanBuilderTests.BuildPlanAsync_ExportKind_PopulatesOrderedPhaseSummaries` | S-AGT-002/G3 |
| 36 | Plan pushed via `POST /workers/{workerId}/events` (Tasks) | K | `src/DevOpsMigrationPlatform.Abstractions/ControlPlaneApi/JobTaskList.cs:12`; ADR-0020 | S-AGT-002/G4 (consumes CP channel seam) |

### module-anatomy-contract.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 7-11 | Surface `IModule.Contract`, `IModuleContract`, 3 definitions | K | `AA/Modules/IModule.cs:73`, `AA/Modules/IModuleContract.cs:12-59` | S-MOD-006 |
| 15-18 | Exactly three aspects Selection/Data/Processing | K | `AA/Modules/IModuleContract.cs:52-58` | R-MOD-016 |
| 19 | `Scope`/`Extensions` legacy, not for new designs | X | `IA/WorkItems/Configuration/WorkItemOptions.cs:14` still binds `Extensions:WorkItem` | R-MOD-016 + W3 |
| 20 | Contract metadata platform-owned, not user-editable | K | `IModuleContract` has getters only, built in code; review | R-MOD-016 |
| 21 | Required entries cannot be disabled | C | `Required` flag exists (`IModuleContract.cs:18`) but no enforcement found; reword to the flag and fold enforcement into W1 | R-MOD-016 + W1 |
| 22 | Capability gaps are connector concerns | M | | R-MOD-012 |
| 23 | Processing entries are behaviour, not package data kinds | K | review | R-MOD-016 |
| 24 | Processing seams singular and canonical | M | constitution 6 | R-CON (one seam) |
| 28-30 | Aspect responsibilities | D | lexicon-level detail; covered by S-MOD-006 | - |

### module-rules.md (guardrail)

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 3 | Checklist, all mandatory | D | process -> speckit | - |
| 9 | Options in `Abstractions/Options/`, init-only | C | options live in `AA/Modules/*ModuleOptions.cs` and `src/DevOpsMigrationPlatform.Abstractions/Options/WorkItemsModuleOptions.cs`; `ModuleIsolationTests.AllModuleOptions_HaveStaticSectionName` | R-MOD-005 |
| 10 | `IOptions<T>` | M | | R-MOD-005 |
| 11 | `IValidateOptions<T>` fail fast | K | `WorkItemModuleExtensionsTests.RegisterWorkItemServices_InvalidWorkItemOptions_ThrowsOptionsValidationException` | R-MOD-005 |
| 15 | Module owns one top-level folder | M | package owner | R-PKG (layout) |
| 16 | Sub-folder layout immutable once versioned | M | | R-PKG (versioning) |
| 17 | All I/O via `IArtefactStore` | C | `IArtefactStore` is `internal` (`src/DevOpsMigrationPlatform.Abstractions.Storage/IArtefactStore.cs:28`); IPackageAccess | M -> R-PKG-003 |
| 21 | Cursor file `/{org}/{project}/.migration/{action}.{module}.cursor.json` | M | `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/PackagePathRouter.cs:37` (prefix is scope-dependent) | S-PKG (checkpoint) |
| 22-24 | Cursor fields, lexicographic skip, first run | M | | R-CON (resume), S-PKG |
| 28-34 | Mandatory chain; module "~100-130 lines" | C | chain includes extensions; line count false (Teams 223, Identities 195, Nodes 191, WorkItems 69 lines, `IA/Modules/*Module.cs`) - drop the size claim | R-MOD-001 |
| 37 | Implements `IModule` | M | | S-MOD-001 |
| 38 | Properties list | C | also `SupportsValidate`, `Contract` (`AA/Modules/IModule.cs:65,73`) | S-MOD-001 |
| 39 | net481 compatibility guards only for crash-prevention, never degrade | M | constitution 10 | R-CON (connectors) |
| 40-41, 44 | Resolve config/endpoints, delegate; no business logic/loops | M | | R-MOD-001 |
| 42 | Constructor-injected list | D | implementation detail, not a rule | - |
| 43 | No `new` orchestrator | K | `WorkItemsModuleArchitectureTests.WorkItemsModule_DoesNotInlineConstructWorkItemOrchestrator` | R-MOD-001 |
| 47 | Orchestrator interface in `Abstractions.Agent` | K | all in `AA/**` | R-MOD-002 |
| 48 | Implementation `internal sealed` in `Infrastructure.Agent` | C | mixed: `NodesOrchestrator` internal (`IA/Modules/NodesOrchestrator.cs:44`), `WorkItemsOrchestrator` public (`IA/WorkItems/WorkItemResolution/WorkItemsOrchestrator.cs:48`); reword to "sealed in Infrastructure.Agent" | R-MOD-002 |
| 49 | Registered singleton, stateless | C | Nodes/Teams/WorkItems scoped (`ModuleServiceCollectionExtensions.cs:166,191`, `TeamsServiceCollectionExtensions.cs:45`), Identities/Inventory/Dependency singleton | R-MOD-002 |
| 50 | Orchestrator handles checkpoint/progress/metrics via `IMigrationMetrics` | C | type is `IPlatformMetrics` (`AA/Telemetry/IPlatformMetrics.cs:15`) | R-MOD-002 |
| 51 | Connector services passed as method params, not ctor-injected | C | WorkItemsOrchestrator takes connector factories in ctor (`ModuleServiceCollectionExtensions.cs:138-165`); reword to "per-job connector services resolved through factories" | R-MOD-002 |
| 52 | Consume seams, no parallel engines | M | | R-CON (one seam) |
| 53-54 | Symmetric shape | M | | R-MOD-003 |
| 57-60 | Package/Adapter/Strategy layer | M | | R-PKG-003, R-CNX, R-MOD-011 |
| 64-66 | `InventoryAsync`, `<Module>/inventory.json` via `IArtefactStore` | C | method is `CaptureAsync`; inventory is `inventory.json` at root/org/project scope (`src/DevOpsMigrationPlatform.Abstractions/PackagePathResolver.cs:77-86`) | S-MOD-001, R-MOD-017 |
| 70-71 | `ValidateAsync` = pre-flight, returns result | C | returns `TaskExecutionResult` (`IModule.cs:85`); pipeline-phases says Validate compares source/target; no Validate job kind (`src/DevOpsMigrationPlatform.Abstractions/Jobs/JobKind.cs`) | open Q2 |
| 75-76 | `PrepareAsync` writes `<Module>/prepare-report.json`, idempotent, no source, no mapping-file edits | C | per module, org/project scope: `NodesOrchestrator.cs:194`, `TeamsOrchestrator.cs:187`, `WorkItemsOrchestrator.cs:478`, `IdentitiesOrchestrator.cs:479` | R-MOD-017 |
| 80-81 | `IIdentityMappingService`, `Identities/unresolved.json` | C | written by `IdentitiesOrchestrator.cs:349` via `IIdentityTranslationTool`; mapping seam `AA/Identity/IIdentityMappingService.cs:10` | R-MOD-018 |
| 85-93 | Test table, export/import assertions | M | testing rules | R-ALL (testing) |
| 97-99 | Docs: XML docs, module guide, ADR | D | process -> speckit | - |
| 103-108 | Connector coverage, no stubs | M | constitution 10 | R-CON (connectors) |
| 112-118 | O-1..O-5 | M | `IMigrationMetrics` -> `IPlatformMetrics` when merged | R-ALL (observability) |
| 120 | Counter in `MigrationCounters` needs row in `QueueCommand.BuildProgressRenderable` | M | `src/DevOpsMigrationPlatform.CLI.Migration/Commands/QueueCommand.cs:1911` | R-CLI |
| 124 | `AddXxxModuleServices` | C | names are `AddWorkItemsModule`, `AddNodesModule`, `AddTeamsModule`, `AddIdentitiesModule` (`ModuleServiceCollectionExtensions.cs:52-62`) | R-MOD-019 |
| 125 | Orchestrator singleton | M | see 49 | R-MOD-002 |
| 126 | Module transient | K | `ModuleServiceCollectionExtensions.cs:167,192`; `TeamsServiceCollectionExtensions.cs:46`; `IdentityServiceCollectionExtensions.cs:38` | R-MOD-019 |
| 127 | Registered in Agent host and harness | K | `src/DevOpsMigrationPlatform.MigrationAgent/MigrationAgentServiceExtensions.cs`, `src/DevOpsMigrationPlatform.TfsMigrationAgent/TfsMigrationAgentServiceExtensions.cs:74-77` | R-MOD-019 |
| 128 | No service locator/static/ambient | C | ambient accessors exist by design (`ICurrent*Accessor`, `IA/CoreAgentServiceExtensions.cs:71`); reword to "no static mutable state in modules" | R-MOD-019 |
| 134-147 | Quick-reject list (13) | M | each restates a rule | R-MOD-001/002/003, R-CON, R-ALL, R-PKG-003 |
| 145 | State only under root or project `.migration/` | M | | S-PKG |
| 146 | Missing `DependsOn` | K | `IModule.cs:33` | R-MOD-007 |
| 147 | Zero-count Export/Import emits Warning | K | review | R-MOD-020 |

### module-model.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 3-9 | DRAFT banner, pointer | D | Q6/Q11 | - |
| 13 | Chain | M | | S-MOD-002 |
| 17 | Module = unit for one data type; "only extension point" | C | contradicted by line 67-75 of same file (four points) | lexicon term Module |
| 21 | Modules don't call other modules | K | `ModuleIsolationTests.WorkItemsModule_SourceFile_DoesNotReferenceOtherModuleOptionsTypes` (partial) | R-MOD-004 |
| 22 | No connectors from other modules | M | | R-MOD-004 |
| 23 | No FS; `IPackageAccess` | M | | R-PKG-003 |
| 24-25 | Modules are dispatch points; no loops | M | | R-MOD-001 |
| 29-37 | Execution shape | M | | S-MOD-001 |
| 41-43 | Split | M | | R-MOD-001/002 |
| 44-45 | WorkItems sequencing; resolution | M | | R-MOD-010/011 |
| 49-52 | Capture dispatch union by name, OrdinalIgnoreCase | K | `src/DevOpsMigrationPlatform.MigrationAgent/JobAgentWorker.cs:1035`; routing tests `JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_WorkitemsId_RoutesToWorkitemsHandler` | S-AGT-004 |
| 55-61 | `ICapture` code | C | returns `Task<TaskExecutionResult>`, not `Task` (`ICapture.cs:39`) | S-MOD-001 |
| 63 | Name = second dot segment of task id | K | same routing tests | S-AGT-004 |
| 67-73 | Extension points table | M | | S-MOD-001 |
| 75 | Tools stateless, pure, no I/O | C->M | contradicts exec rule 28 | R-MOD-015 |
| 78 | `DependencyCapture` pure ICapture; TFS must not register | K | `IA/Analysis/DependencyCapture.cs:30`; `TfsMigrationAgentServiceExtensions.cs:79` | R-AGT-002 |
| 82 | O-1..O-4 | M | | R-ALL |
| 86-88 | Simulated export/import tests; zero-item Simulated forbidden | M | | R-ALL (testing) |
| 92 | Every module has `Enabled` | K | `IA/Context/JobExecutionPlanBuilder.cs:1119` | R-MOD-005 |
| 93-94 | Config path, IOptions | M | | R-MOD-005 |
| 98 | Failure isolation | M | | B-AGT-005 |
| 99 | No references to other module instances | M | | R-MOD-004 |
| 100 | DI extension methods in module assembly | M | | R-MOD-019 |

### orchestrator-model.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 3-7 | DRAFT banner | D | | - |
| 13-59 | Chain, purpose, boundary rules, runtime shape, WorkItems workflow, invariants (18 statements) | M | every line restates orchestrator-contract or constitution; stage names verified `WorkItemsOrchestrator.cs:520` | R-MOD-002/003/010/011, R-CON |
| 21-23, 62-67 | Related pointers | D | Q1 | - |

### pipeline-phases.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 7 | Inventory + analyse sub-phase with `IAnalyser` | K | `JobPlanOrchestratorTests.ExportAsync_WithCaptureAndAnalysePrerequisites_RunsThemBeforeExport` | B-AGT-009 |
| 8 | Export runs Inventory first if not done | C | export plan always includes capture+analyse prerequisites; skipped when complete (same test, `ExportAsync_WhenInventoryMarkerExists_DoesNotSkipPrerequisitesInExecutor`) | B-AGT-009 |
| 9 | Prepare validates node structure, identity, permissions | C | permissions check not found; Prepare writes readiness reports per module | R-MOD-017 |
| 10 | Import runs Prepare first | C | always runs, not "if not already done": `JobAgentWorkerDispatchTests.OnJobAsync_Import_RunsPrepareBeforeImportPhaseExecution` | B-AGT-010 |
| 11 | Validate compares source/target | C | no Validate job kind; module `ValidateAsync` exists; backlog | open Q2 |
| 12 | Migrate chains all five | C | Migrate = export then import task sets: `JobExecutionPlanBuilderTests.BuildPlanAsync_MigrateKind_ContainsOrderedExportThenImportTaskSets` | B-AGT-011 |
| 16 | Each phase re-runnable independently | M | | R-CON (resume) |
| 20-21 | Auto pre-phases | M | | B-AGT-009/010 |
| 27-31 | Phase outputs table | D | wrong paths (`Identities/prepare-report.json` only, `<module>-import.cursor`, `validation-report.json` not in src); package layout is PKG-owned | S-PKG (layout) |
| 35 | Phases run by agents, never CP | M | constitution 3 | R-CON |
| 36 | Outputs readable by operators | K | package is plain files | R-AGT-003 |
| 37 | All phases resumable via cursor | M | | R-CON (resume) |
| 41-43 | Related | D | | - |

### architecture/agent-task-execution.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 1-8 | Tag + "moved to" pointer | D | Q11 | - |
| 12-13 | Validating tests `JobPlanExecutorTests.cs`, `PlanDrivenExecutionSteps.cs` | C | neither exists; real file `T-IA/Context/JobPlanOrchestratorTests.cs` | B-AGT-001..004 |
| 17-21 | Dependency/resume semantics (5) | M | proven | B-AGT-002/003/004 |

### architecture/execution-model.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 3-6 | Pointers | D | | - |
| 10 | Hierarchy Module -> Orchestrator -> Extension -> (Adapter/Tool/PackageAccess) | C | merge with orch-contract chain into one statement | S-MOD-002 |
| 12 | Module builds extension list | C->X | see exec 77 | R-MOD-009, W1 |
| 13 | Orchestrator description | M | | R-MOD-002 |
| 14 | Extension description | M | | R-MOD-008/012/013 |
| 15 | Adapter: three implementors | M | | R-CNX, R-CON |
| 16 | Tool "pure stateless" | C->M | contradicts exec rule 28 | R-MOD-015 |
| 17 | PackageAccess sole boundary | M | | R-PKG-003 |
| 21-24 | Invariants | M | | R-MOD-003, R-ALL |

### architecture/module-anatomy.md

| 1-16 | Pointer file | D | Q11 | - |

### architecture/readme.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 7-8 | Only read the subsystem file you edit | D | process/reading rule -> speckit | - |
| 14-16 | CLI, TUI, CP rows | M | | CLI/CP READMEs |
| 17 | Migration Agent runs all phases for .NET 10 sources | C | it runs net10 connectors (ADO, Simulated) for any phase; wording "sources" is wrong for import | R-AGT-001 |
| 18 | TFS Export Agent: Export only, net481, Windows | C | `TfsJobAgentWorker` handles Export, Import, Inventory, Dependencies (`src/DevOpsMigrationPlatform.TfsMigrationAgent/TfsJobAgentWorker.cs:114-123`) | R-AGT-001 |
| 19-21 | Package, Package Manager, State Store rows | M | `IStateStore` is internal | PKG README |
| 26-33 | Data flow; CP never executes; agents write package | M | constitution 1-3 | R-CON |
| 37-39 | Config loading: agent writes `migration-config.json`, loads via `IOptions<MigrationPlatformOptions>` | C | loaded as `IConfiguration` through `IPackageMigrationConfigLoader` and exposed by `ICurrentPackageConfigAccessor` (`AA/Context/ICurrentPackageConfigAccessor.cs:13`) | S-AGT-003 |
| 45-47 | Three read channels | M | exist (`src/DevOpsMigrationPlatform.ControlPlane/Controllers/ProgressController.cs:57`, `TelemetryController.cs:42`, `DiagnosticsController.cs:39`); CP-owned; ingest is ADR-0020 | S-CP (read API) |
| 51-54 | Subsystem table | D | pointers | - |
| 58-62 | Guardrails | M | `IArtefactStore`/`IStateStore` wording is drift (internal types) | R-CON, R-PKG-003, R-MOD-004 |
| 63 | Tools and Analysers distinct extension points, full observability | M | | S-MOD-001, R-ALL |
| 64 | Analysers run after declared module deps; never connect to source/target | K | `AA/Modules/DependencyPhase.cs:42` (Analyse phase); review for no-connection | R-MOD-021 |

## 3. Proposed entries

### docs/specs/modules/contracts.md

### S-MOD-001: Module phase contract

The one in-process contract by which the agent drives a module, a pure capture handler or an analyser.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/Modules/IModule.cs`
- **Consumers:** system:agent (`JobPlanOrchestrator`, `JobAgentWorker`)
- **Kind:** in-process interface
- **Surface:** `IModule : ICapture` (`Name`, `DependsOn`, `Supports{Inventory,Export,Prepare,Import,Validate}`, `Contract`, `CaptureAsync`, `ExportAsync`, `PrepareAsync`, `ImportAsync`, `ValidateAsync`, each returning `Task<TaskExecutionResult>`); `ICapture`; `IAnalyser`
- **Guarantees:**
  1. Every module carries all five phase methods in one type.
  2. A pure `ICapture` takes part in inventory capture only.
  3. An `IAnalyser` runs after inventory capture and writes analysis artefacts to the package.
- **Forbidden:** a phase-specific module type; a compile-time guard that removes a phase method.
- **Checked by:** review
- **Source:** ADR-0017
- **See:** R-MOD-001, R-MOD-003

### S-MOD-002: Module orchestrators

The per-concern workflow contracts a module delegates to: Module, then Orchestrator, then Extensions, then Adapter, Tool or Package.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/Modules/`
- **Consumers:** system:modules (module wrappers)
- **Kind:** in-process interface
- **Surface:** `IWorkItemsOrchestrator`, `INodesOrchestrator`, `ITeamsOrchestrator`, `IIdentitiesOrchestrator`, `IDependencyOrchestrator`, `IInventoryOrchestrator`, `IWorkItemsNodeReadinessOrchestrator`, `IWorkItemExportOrchestrator`, `IWorkItemExportOrchestratorFactory`
- **Guarantees:**
  1. One orchestrator abstraction per concern carries every phase that concern supports.
  2. Orchestrators own the entity loop, checkpointing, progress and metrics.
- **Forbidden:** an orchestrator split by phase or direction.
- **Checked by:** `test:WorkItemsModuleArchitectureTests.WorkItemsModule_UsesSingleWorkItemsOrchestratorAbstraction`
- **Source:** ADR-0017
- **See:** R-MOD-002

### S-MOD-003: Module extension

The single cross-cutting contract for one capability's export and import logic.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/IModuleExtension.cs`
- **Consumers:** system:modules (orchestrators)
- **Kind:** in-process interface
- **Surface:** `IModuleExtension` (`Module`, `Name`, `Order`, `SupportsExport`, `SupportsImport`, `IsEnabled`, `ExportAsync`, `ImportAsync`); `IExtensionContext` (`Organisation`, `ProjectName`, `EntityId`, `TargetEntityId`, `Package`)
- **Guarantees:**
  1. Extensions run in `Order` for the module named by `Module`.
  2. The host module's concrete context record implements `IExtensionContext`.
- **Forbidden:** an `I{Domain}Extension` sub-interface.
- **Checked by:** review
- **Source:** ADR-0017
- **See:** R-MOD-008

### S-MOD-004: Connector capability

How an extension learns whether the active connector supports a concern.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/IConnectorCapabilityProvider.cs`
- **Consumers:** system:modules (extensions); system:connectors register providers and adapters (`ITeamBoardAdapter`, `IIdentityAdapter`)
- **Kind:** in-process interface
- **Surface:** `IConnectorCapabilityProvider.Has(ConnectorCapability)`; `ConnectorCapability` `[Flags]` (`None`, `BoardColumns`, `BoardRows`, `CardRules`, `Backlogs`, `TaskboardColumns`, `TeamSettings`, `TeamIterations`, `TeamMembers`, `TeamCapacity`, `TeamAreaPaths`, `WorkItemComments`; composites `BoardConfig`, `TeamCapabilities`)
- **Guarantees:**
  1. A host with no registered provider resolves an explicit `None` declaration.
- **Forbidden:** a null check on an adapter as a capability guard.
- **Checked by:** `test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport`
- **Source:** ADR-0024
- **See:** R-MOD-012

### S-MOD-005: Tools

Run-wide singleton services that modules' orchestrators and extensions consume through DI.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/Tools/`
- **Consumers:** system:modules (orchestrators, extensions)
- **Kind:** in-process interface
- **Surface:** `INodeTranslationTool`, `IIdentityTranslationTool`, `IEmbeddedImageReferenceTool`, field transform
- **Guarantees:**
  1. One instance per run, configured once under `MigrationPlatform:Tools:{Tool}`.
- **Forbidden:** a tool in a module's extension list.
- **Checked by:** `test:ToolTaxonomyArchitectureTests.WorkItemsModule_ContainsNoTypeNamedTool`
- **Source:** ADR-0026
- **See:** R-MOD-015

### S-MOD-006: Module anatomy

The platform-owned description of a module's configuration aspects.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/Modules/IModuleContract.cs`
- **Consumers:** system:platform (schema generation), system:cli
- **Kind:** in-process interface
- **Surface:** `IModule.Contract`, `IModuleContract` (`ModuleName`, `Selection`, `Data`, `Processing`), `ISelectionDefinition`, `IDataDefinition`, `IProcessingDefinition` (`Name`, `Required`)
- **Guarantees:**
  1. A module's config has exactly the aspects Selection, Data and Processing.
- **Forbidden:** user-editable contract metadata.
- **Checked by:** review
- **Source:** ADR-0017
- **See:** R-MOD-016

### docs/specs/modules/rules.md

### R-MOD-001: A module is a thin front for its orchestrator

A module resolves configuration and endpoints and delegates each phase to its orchestrator, which DI creates. Forbidden: entity loops, cursor progression, stage sequencing or `new` of an orchestrator in a module.

- **Why:** uniform thin modules keep workflow logic in one place per concern.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/*Module.cs`
- **Checked by:** `test:WorkItemsModuleArchitectureTests.WorkItemsModule_DoesNotInlineConstructWorkItemOrchestrator`
- **Source:** ADR-0017
- **See:** S-MOD-001, S-MOD-002

### R-MOD-002: An orchestrator owns one concern's workflow

Each concern has one orchestrator, declared in `Abstractions.Agent`, implemented as a sealed class in `Infrastructure.Agent` and registered in DI; it owns the entity loop, checkpointing, progress events and `IPlatformMetrics`. It leaves capability logic to extensions and SDK calls to adapters.

- **Why:** one workflow owner per concern makes resume and telemetry consistent.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/*Orchestrator.cs`
- **Checked by:** `test:WorkItemsModuleArchitectureTests.WorkItemsModule_UsesSingleWorkItemsOrchestratorAbstraction`
- **Source:** ADR-0017
- **See:** S-MOD-002

### R-MOD-003: Every layer carries both directions in one type

Modules, orchestrators, extensions and adapters each expose export and import in one contract, with the same phase shape on every connector. Forbidden: export-only or import-only types; `#if` guards that remove phase methods.

- **Why:** connector differences belong in adapters and capabilities, not in contract shape.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions.Agent/**`
- **Checked by:** review
- **Source:** ADR-0017, ADR-0018
- **See:** S-MOD-001, S-MOD-002

### R-MOD-004: Modules are isolated from each other

A module references no other module's instance, options or connector services.

- **Why:** isolation lets one module fail or change without touching another.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/**`
- **Checked by:** `test:ModuleIsolationTests.WorkItemsModule_SourceFile_DoesNotReferenceOtherModuleOptionsTypes`
- **Source:** ADR-0017
- **See:** R-MOD-001

### R-MOD-005: Module options bind from their own section

Each module's options bind through `IOptions<T>` from `MigrationPlatform:Modules:{ModuleName}`, carry an `Enabled` flag and a unique static `SectionName`, and fail fast through `IValidateOptions<T>`.

- **Why:** one section per module keeps config discoverable and schema-generated.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**/*ModuleOptions.cs`
- **Checked by:** `test:ModuleIsolationTests.AllModuleOptions_SectionNames_AreUnique`
- **Source:** ADR-0017
- **See:** S-MOD-006

### R-MOD-007: Modules declare their dependencies

Every module declares `DependsOn`, and the plan builder orders tasks from it.

- **Why:** explicit dependencies drive deterministic task order and skip propagation.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/*Module.cs`
- **Checked by:** `test:JobPlanOrchestratorTests.ImportAsync_WorkItemsDependsOnIdentities_WaitsForIdentities`
- **Source:** ADR-0010
- **See:** B-AGT-002

### R-MOD-008: An extension is one module-neutral capability

An extension implements `IModuleExtension` directly, covers one capability, keeps no state between entities and has a `Name` unique within its module.

- **Why:** neutral, single-purpose extensions can be bound to any module.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/Extensions/*.cs`
- **Checked by:** review
- **Source:** ADR-0017
- **See:** S-MOD-003

### R-MOD-009: The orchestrator selects and orders its extensions

The orchestrator keeps the registered extensions whose `Module` matches and whose `IsEnabled` is true, sorts them by `Order`, and splits them by `SupportsExport` and `SupportsImport`.

- **Why:** one selection rule makes the extension run order deterministic.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/*Orchestrator.cs`
- **Checked by:** review (backlog: test for selection; mandatory tier W1)
- **Source:** ADR-0017
- **See:** S-MOD-003

### R-MOD-010: WorkItems import runs in three marked stages

WorkItems import assembles startup policy, then runs node readiness, then dispatches revisions in deterministic order, emitting the stage markers `StartupPolicy`, `NodeReadiness` and `RevisionDispatch`.

- **Why:** fixed stage boundaries make import progress and resume visible.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/WorkItemResolution/WorkItemsOrchestrator.cs`
- **Checked by:** review (backlog: stage-marker test)
- **Source:** ADR-0017
- **See:** S-MOD-002

### R-MOD-011: Resolution strategy selection fails closed

An explicit resolution strategy the active connector does not support raises an error; `NullResolutionStrategy` is used only when the connector resolves through the idmap alone.

- **Why:** a silent fallback would import duplicates.
- **Applies to:** `src/**/WorkItemResolution/**`
- **Checked by:** `test:SimulatedResolutionStrategyFactoryTests.CreateAsync_WhenStrategyIsExplicit_ThrowsInvalidOperationException`
- **Source:** ADR-0017
- **See:** S-MOD-002

### R-MOD-012: Extensions gate adapter calls on connector capability

An extension calls `IConnectorCapabilityProvider.Has(...)` before using its adapter and returns Skipped when the capability is absent.

- **Why:** the capability flag, not a null adapter, is the one guard for connector gaps.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/Extensions/*.cs`
- **Checked by:** `test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport`
- **Source:** ADR-0024
- **See:** S-MOD-004

### R-MOD-013: An extension owns its options and enablement

Each extension binds its own distinct `IOptions<T>`, and its parameterless `IsEnabled` answers purely from that object. Forbidden: reading a shared module-wide options object.

- **Why:** adding an extension never edits a central config class.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/Extensions/*.cs`
- **Checked by:** review (code currently breaks it, W2)
- **Source:** ADR-0017
- **See:** S-MOD-003

### R-MOD-014: Extensions propagate cancellation

An extension rethrows `OperationCanceledException`.

- **Why:** swallowed cancellation leaves a job running after the operator stops it.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/Extensions/*.cs`
- **Checked by:** review
- **Source:** ADR-0003
- **See:** S-MOD-003

### R-MOD-015: A tool is a run-wide singleton service

A tool is one DI singleton configured once under `MigrationPlatform:Tools:{Tool}`; it may perform I/O and hold run-wide derived state, and is safe for concurrent use. Forbidden: per-consumer state, per-consumer config, or a tool in an extension list.

- **Why:** tools provide one shared service, extensions extend behaviour.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Tools/**`
- **Checked by:** `test:ToolTaxonomyArchitectureTests.WorkItemsModule_ContainsNoTypeNamedTool`
- **Source:** ADR-0026
- **See:** S-MOD-005

### R-MOD-016: Module config uses Selection, Data and Processing

A module's config has the three aspects Selection, Data and Processing, and its contract marks each entry `Required` or optional. Processing entries describe runtime behaviour, never package data.

- **Why:** one anatomy keeps every module's config shape predictable.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**/*Options.cs`, `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/*Module.cs`
- **Checked by:** review (W3 removes `Extensions:WorkItem`)
- **Source:** ADR-0017
- **See:** S-MOD-006

### R-MOD-017: Prepare writes a per-module readiness report

A module's Prepare reads the package and the target, never the source, and writes `prepare-report.json` under its module folder for each project; it leaves user-edited mapping files unchanged.

- **Why:** an operator reviews readiness before any target write.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/*Orchestrator.cs`
- **Checked by:** review
- **Source:** ADR-0001
- **See:** S-MOD-001

### R-MOD-018: Identities are resolved only through the identity seams

Modules resolve identities through `IIdentityMappingService` and `IIdentityTranslationTool`; unmapped identities are written to `Identities/unresolved.json`.

- **Why:** one identity path keeps mapping consistent across modules.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**`
- **Checked by:** review
- **Source:** ADR-0017
- **See:** S-MOD-005

### R-MOD-019: Modules register through their DI extension method

Each module registers through `Add{Module}Module` in its own assembly, with the module as transient `IModule`, and both agent hosts call it. Forbidden: static mutable state in a module.

- **Why:** one registration path keeps both agents and the test harness identical.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/*ServiceCollectionExtensions.cs`
- **Checked by:** review
- **Source:** ADR-0017
- **See:** R-AGT-001

### R-MOD-020: An empty export or import logs a warning

A module phase that completes with zero items emits a `Warning` log.

- **Why:** silent zero-count runs hide misconfiguration.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**/*Orchestrator.cs`
- **Checked by:** review
- **Source:** ADR-0017
- **See:** R-MOD-002

### R-MOD-021: Analysers run after their dependencies and touch no endpoint

An analyser runs after the modules it depends on complete and reads only the package.

- **Why:** analysis must be reproducible from the package alone.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Analysis/**`
- **Checked by:** review
- **Source:** ADR-0001
- **See:** S-MOD-001

### docs/specs/agent/contracts.md

### S-AGT-001: Job plan execution

The agent's single entry for running a persisted task plan.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Context/IJobPlanOrchestrator.cs`
- **Consumers:** system:agent (`JobAgentWorker`, `TfsJobAgentWorker`)
- **Kind:** in-process interface
- **Surface:** `IJobPlanOrchestrator` (`DispatchTasksAsync`, `ExportAsync`, `ImportAsync`), `JobTaskList`, `JobTask`, `JobTaskStatus` (`Pending`, `Running`, `Completed`, `Failed`, `Skipped`)
- **Guarantees:**
  1. Tasks run in dependency tiers and every status change is persisted to `.migration/plan.json`.
  2. Only `Completed` satisfies a dependency.
- **Forbidden:** a second plan executor.
- **Checked by:** `test:JobPlanOrchestratorTests.DispatchTasksAsync_WithPackageBoundary_PersistsPlanViaPackageMeta`
- **Source:** ADR-0010
- **See:** B-AGT-001, B-AGT-002

### S-AGT-002: Job plan builder

Builds or reuses the task plan for a job.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Context/IJobExecutionPlanBuilder.cs`
- **Consumers:** system:agent workers
- **Kind:** in-process interface
- **Surface:** `IJobExecutionPlanBuilder.BuildAndSaveAsync`
- **Guarantees:**
  1. The plan derives from job kind, enabled modules and `DependsOn`.
  2. A persisted plan of the same kind is reused; a kind mismatch rebuilds.
  3. The plan exposes ordered task rows and phase summaries.
  4. The plan reaches the control plane only as a Tasks event on `POST /workers/{workerId}/events`.
- **Checked by:** `test:JobExecutionPlanBuilderTests.BuildAndSaveAsync_ForKindMismatch_DeletesPlanAndBuildsFreshForRequestedKind`
- **Source:** ADR-0010, ADR-0020
- **See:** B-AGT-006

### S-AGT-003: Runtime job context

How the active job's config, identity and endpoints reach runtime code.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Context/`
- **Consumers:** system:modules, checkpointing, connectors
- **Kind:** in-process interface
- **Surface:** `IPackageMigrationConfigLoader`, `ICurrentPackageConfigAccessor`, `ICurrentAgentJobContextAccessor`, `ICurrentJobEndpointAccessor`, `IAgentJobContext`, `PackageConfigNotFoundException`
- **Guarantees:**
  1. The job's config payload is written to the package and loaded from it before any module runs.
  2. Accessors are set before execution and cleared at job end, including on failure.
  3. Missing package config stops the job before any module runs.
- **Checked by:** `test:JobAgentWorkerDispatchTests.OnJobAsync_WhenMigrationExecutionThrows_ClearsCurrentPackageConfigAccessor`
- **Source:** ADR-0005
- **See:** B-AGT-007, B-AGT-008

### S-AGT-004: Capture dispatch

How `capture.*` tasks find their handler.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.MigrationAgent/JobAgentWorker.cs`
- **Consumers:** system:agent (`JobPlanOrchestrator`)
- **Kind:** in-process interface
- **Surface:** `IReadOnlyDictionary<string, ICapture>` built by `BuildCaptureHandlers`
- **Guarantees:**
  1. Handlers are every `IModule` with `SupportsInventory` plus every pure `ICapture`, de-duplicated by `Name` ignoring case.
  2. The task id's second dot-segment selects the handler.
  3. A task with no handler fails without throwing.
- **Checked by:** `test:JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_NoMatchingHandler_LogsErrorAndFailsTask`
- **Source:** ADR-0017
- **See:** S-MOD-001

### docs/specs/agent/rules.md

### R-AGT-001: Two agent hosts split by runtime, not by phase

The net10 Migration Agent hosts the Azure DevOps Services and Simulated connectors; the net481 TFS Migration Agent hosts the TeamFoundationServer connector, registers the same Identities, Nodes, Teams and WorkItems modules, and handles Export, Import, Inventory and Dependencies jobs.

- **Why:** the TFS object model needs net481, while modules and phases stay identical across runtimes.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/**`, `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** `test:TeamMigrationOrchestratorContractTests.Type_IsAvailable_ForNet481Build`
- **Source:** ADR-0013, ADR-0018
- **See:** R-MOD-019

### R-AGT-002: The TFS agent registers no dependency capture

The TFS agent does not register `DependencyCapture`, and its plan builder emits no `capture.dependencies.*` tasks.

- **Why:** TFS sources do not support per-project dependency capture.
- **Applies to:** `src/DevOpsMigrationPlatform.TfsMigrationAgent/TfsMigrationAgentServiceExtensions.cs`
- **Checked by:** review
- **Source:** ADR-0018
- **See:** S-AGT-004

### R-AGT-003: Phase outputs are operator-readable files

Every phase writes its outputs as plain files in the package that an operator can inspect.

- **Why:** the package is the source of truth and must be auditable by hand.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**`
- **Checked by:** review
- **Source:** ADR-0001
- **See:** R-PKG-003

### docs/specs/agent/behaviour.md

### B-AGT-001: Plan tiers run in dependency order

A task runs only after every task in its `DependsOn` has completed.

- **Proven by:** `test:JobPlanOrchestratorTests.ImportAsync_WorkItemsDependsOnIdentities_WaitsForIdentities`
- **Seams:** S-AGT-001/G1
- **Rules:** R-MOD-007

### B-AGT-002: A failed or skipped dependency skips its dependents

When a dependency is `Failed` or `Skipped`, pending dependents are marked `Skipped` without running.

- **Proven by:** `test:JobPlanOrchestratorTests.DispatchTasksAsync_SkippedDependency_SkipsDependentTaskWithoutInvokingHandler`, `test:JobPlanOrchestratorTests.ImportAsync_IdentitiesFails_WorkItemsSkipped`
- **Seams:** S-AGT-001/G2

### B-AGT-003: A completed dependency on resume lets dependents run

On resume, a dependency already `Completed` in the persisted plan lets its pending dependents run.

- **Proven by:** `test:JobPlanOrchestratorTests.ImportAsync_PartialResume_CompletedDependencyAllowsDependentTaskToRun`
- **Seams:** S-AGT-001/G2

### B-AGT-004: Crash recovery resets running tasks

Loading a persisted plan resets `Running` tasks to `Pending`.

- **Proven by:** `test:JobPlanOrchestratorTests.LoadOrResetAsync_RunningTasksAreResetToPending`
- **Seams:** S-AGT-001/G1

### B-AGT-005: A failed task does not cancel its siblings

One task's failure leaves independent tasks in the same tier running to completion.

- **Proven by:** `test:JobPlanOrchestratorTests.ImportAsync_FailedTaskDoesNotCancelSiblings`
- **Seams:** S-AGT-001

### B-AGT-006: A compatible persisted plan is reused

`BuildAndSaveAsync` returns the persisted plan of the same kind with its statuses, and rebuilds for a different kind.

- **Proven by:** `test:JobExecutionPlanBuilderTests.BuildAndSaveAsync_PartiallyCompletedPlan_ReturnsExistingPlanWithMixedStatuses`, `test:JobExecutionPlanBuilderTests.BuildAndSaveAsync_ForKindMismatch_DeletesPlanAndBuildsFreshForRequestedKind`
- **Seams:** S-AGT-002/G2

### B-AGT-007: Runtime accessors expose only the active job

Accessors expose a value only between set and clear, and are cleared when execution throws.

- **Proven by:** `test:CurrentRuntimeContextAccessorsTests.CurrentJobEndpointAccessor_Clear_RemovesSourceAndTarget`, `test:JobAgentWorkerDispatchTests.OnJobAsync_WhenMigrationExecutionThrows_ClearsCurrentPackageConfigAccessor`
- **Seams:** S-AGT-003/G2

### B-AGT-008: Missing package config fails the job before modules run

An absent package config raises `PackageConfigNotFoundException`, signals a terminal failure and runs no module.

- **Proven by:** `test:PackageMigrationConfigLoaderTests.LoadAsync_WhenFileAbsent_ThrowsPackageConfigNotFoundException`, `test:JobAgentWorkerDispatchTests.OnJobAsync_WhenConfigAbsent_DoesNotExecuteModules`
- **Seams:** S-AGT-003/G3

### B-AGT-009: Export runs capture and analyse first

An export plan runs its capture and analyse prerequisites before export tasks.

- **Proven by:** `test:JobPlanOrchestratorTests.ExportAsync_WithCaptureAndAnalysePrerequisites_RunsThemBeforeExport`
- **Seams:** S-AGT-001

### B-AGT-010: Import runs Prepare first

An import job runs Prepare before the import phase.

- **Proven by:** `test:JobAgentWorkerDispatchTests.OnJobAsync_Import_RunsPrepareBeforeImportPhaseExecution`
- **Seams:** S-AGT-001

### B-AGT-011: Migrate plans export then import

A Migrate job's plan holds the export task set followed by the import task set.

- **Proven by:** `test:JobExecutionPlanBuilderTests.BuildPlanAsync_MigrateKind_ContainsOrderedExportThenImportTaskSets`
- **Seams:** S-AGT-002/G1

### Lexicon (docs/specs/lexicon.md)

- **Module:** the unit that runs one data type (WorkItems, Teams, Nodes, Identities) through the phases.
  - **Not:** plugin, handler.
  - **In code:** `IModule`
- **Extension:** one capability bound to a module and run by its orchestrator.
  - **Not:** tool, plug-in.
  - **In code:** `IModuleExtension`
- **Tool:** a run-wide singleton service consumed through DI.
  - **Not:** extension, helper.
  - **In code:** `I{Concern}Tool`, `MigrationPlatform:Tools:*`

## 4. Work items (change the code)

- **W1** Extension tiers (exec-contract 77-81, anatomy 21): implement Default/Mandatory/Optional binding per module, fail-closed error when a mandatory extension is disabled, and enforce `Required` contract entries; or Martin drops the tier rule (Q1).
- **W2** Teams extensions read shared `TeamsModuleOptions.Data` (`TeamCapacityTeamExtension.cs:47`, `TeamIterationsTeamExtension.cs:52`, `TeamMembersTeamExtension.cs:50`): give each its own options type, as `BoardConfigTeamExtension` does.
- **W3** `WorkItemOptions.SectionName = "Extensions:WorkItem"` (`IA/WorkItems/Configuration/WorkItemOptions.cs:14`) uses the legacy `Extensions` aspect: move under `MigrationPlatform:Modules:WorkItems`.
- **W4** Stale code comment `TfsMigrationAgentServiceExtensions.cs:73` "export-only on net481" contradicts import support in `TfsJobAgentWorker.cs:118`: fix the comment.
- Backlog (Q10, no proving test): WorkItems stage markers (R-MOD-010), extension selection (R-MOD-009), zero-count warning (R-MOD-020), Validate phase / `validation-report.json`.

## 5. Merge clusters and open questions

Merge clusters (survivor first):
- **R-CON one seam** <- exec 11, orch 2/7, orch-model invariant, anatomy 7, module-rules 52 (adds to the known 5-file repeat).
- **R-CON connectors / no stubs** <- module-rules 39, 103-108, quick-reject "stub", exec-model 15.
- **R-PKG-003** <- exec 8, 30; module-rules 17, 57, 65, 144; module-model 23; readme 62; exec-model 17 (all `IArtefactStore`/`IStateStore` wording is drift).
- **R-MOD-003** <- exec 1, 2; orch 8, 9, 10; orch-model 31-32, 58; module-rules 53-54; exec-model 21.
- **R-MOD-002** <- orch 1, 3, Responsibility table; orch-model 27-29; module-rules 47-54, 125; exec-model 13.
- **R-MOD-001** <- module-model 24-25, 41; orch-model 57; module-rules 40-44, quick-reject 137-139.
- **R-MOD-015** <- module-model 75, exec-model 16 (both say "pure, no I/O", now wrong).
- **B-AGT-001..004** <- task-execution 1-5, agent-task-execution 17-21.
- **R-ALL observability** <- exec 3, module-rules 110-118, module-model 82, readme 63, exec-model 23.
- **R-ALL testing** <- module-rules 85-93, module-model 86-88, exec-model 24.
- **R-CNX adapter rules** <- exec 22-26.
- **S-CP read API** <- readme 45-47.

Open questions for Martin:
1. Extension tiers (Default/Mandatory/Optional, fail-closed): build them (W1) or drop the rule and keep the as-built R-MOD-009?
2. Validate phase: there is no `Validate` job kind and no `validation-report.json`. Is Validate still a product phase (backlog item) or only a per-module pre-flight?
3. Orchestrator lifetime: rule said singleton, code mixes scoped and singleton. Accept "registered in DI" (as proposed) or require one lifetime?
4. Adapter rules 22-26 and `ConnectorCapability`: own them in CNX or MOD? Proposed S-MOD-004 owner is modules, adapters in CNX.
5. Modules' chain wording: adopt one chain "Module -> Orchestrator -> Extension -> Adapter | Tool | Package" and retire "Package + Adapter(s) + Strategy(s)"?
