---
kind: contracts
system: agent
prefix: AGT
---

# Agent runtime contracts

### S-AGT-001: Job plan execution

The agent's single entry for running a persisted task plan.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Context/IJobPlanOrchestrator.cs`
- **Consumers:** system:agent (`JobAgentWorker`, `TfsJobAgentWorker`)
- **Kind:** in-process interface
- **Surface:** `IJobPlanOrchestrator` (`DispatchTasksAsync`, `ExportAsync`, `ImportAsync`), `JobTaskList`, `JobTask`, `JobTaskStatus` (`Pending`, `Running`, `Completed`, `Failed`, `Skipped`)
- **Guarantees:**
  1. Tasks run in dependency tiers, independent tasks run concurrently, and every status change is persisted to `.migration/plan.json` through S-PKG-001.
  2. Only `Completed` satisfies a dependency; a `Failed` or `Skipped` dependency skips its dependants.
  3. Loading a persisted plan resets `Running` tasks to `Pending`.
  4. A failing task is recorded in `.migration/errors.json` and does not cancel its siblings.
- **Forbidden:** a second plan executor.
- **Checked by:** `test:JobPlanOrchestratorTests.DispatchTasksAsync_WithPackageBoundary_PersistsPlanViaPackageMeta`, `test:JobPlanOrchestratorTests.LoadOrResetAsync_RunningTasksAreResetToPending`
- **Source:** ADR-0010
- **See:** R-AGT-026

### S-AGT-002: Job plan builder

Builds or reuses the task plan for a job.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Context/IJobExecutionPlanBuilder.cs`
- **Consumers:** system:agent (`JobAgentWorker`, `TfsJobAgentWorker`)
- **Kind:** in-process interface
- **Surface:** `IJobExecutionPlanBuilder.BuildAndSaveAsync`, `JobTaskList`, `JobTask`
- **Guarantees:**
  1. The plan derives from the job kind, the enabled modules and their `DependsOn`; dependencies on disabled or unknown modules are omitted.
  2. A persisted plan of the same kind is reused with its statuses; a kind mismatch rebuilds it.
  3. The plan exposes ordered task rows and phase summaries.
  4. The plan reaches the control plane only as a Tasks event on `POST /workers/{workerId}/events`, before the job reports ready.
- **Forbidden:** a dependency cycle in a built plan.
- **Checked by:** `test:JobExecutionPlanBuilderTests.BuildAndSaveAsync_ForKindMismatch_DeletesPlanAndBuildsFreshForRequestedKind`, `test:JobExecutionPlanBuilderTests.BuildPlanAsync_ExportKind_PopulatesOrderedPhaseSummaries`
- **Source:** ADR-0010, ADR-0020, ADR-0027

### S-AGT-003: Runtime job context

How the active job's config, identity and endpoints reach runtime code.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Context/ICurrentPackageConfigAccessor.cs`
- **Consumers:** system:agent (modules, tools, checkpointing), system:connectors
- **Kind:** in-process interface
- **Surface:** `IPackageMigrationConfigLoader`, `ICurrentPackageConfigAccessor`, `ICurrentAgentJobContextAccessor`, `ICurrentJobEndpointAccessor`, `IAgentJobContext`, `PackageConfigNotFoundException`
- **Guarantees:**
  1. The job's config payload is written to `.migration/migration-config.json` and loaded from the package before any module runs.
  2. Accessors expose a value only between set and clear, and are cleared at job end, including on failure.
  3. Missing package config stops the job with a terminal failure before any module runs.
  4. Tool options bind from the active job's config, never from another job's.
- **Checked by:** `test:JobAgentWorkerDispatchTests.OnJobAsync_WhenMigrationExecutionThrows_ClearsCurrentPackageConfigAccessor`, `test:PackageMigrationConfigLoaderTests.LoadAsync_WhenPackageBoundaryAvailable_ReadsViaPackageBoundary`
- **Source:** ADR-0005, ADR-0008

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
- **Checked by:** `test:JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_NoMatchingHandler_LogsErrorAndFailsTask`, `test:JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_WorkitemsId_RoutesToWorkitemsHandler`
- **Source:** ADR-0014, ADR-0017
- **See:** S-AGT-006

### S-AGT-005: Checkpointing

The services that read and write resume cursors, continuation tokens and the migrate phase record, all through S-PKG-001.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Checkpointing/ICheckpointingService.cs`
- **Consumers:** system:agent (job workers, export and import orchestrators)
- **Kind:** in-process interface
- **Surface:** `ICheckpointingService` (`ReadCursorAsync`, `WriteCursorAsync`, `DeleteCursorAsync`, `ReadContinuationTokenAsync`, `WriteContinuationTokenAsync`, `DeleteContinuationTokenAsync`), `IPhaseTrackingService` (`ReadPhaseRecordAsync`, `WritePhaseRecordAsync`, `DeletePhaseRecordAsync`), `CursorEntry`, `CursorStage`, `JobPhaseRecord`, `BatchContinuationToken`
- **Guarantees:**
  1. A cursor holds `lastProcessed`, `stage`, `updatedAt` and work-item counters.
  2. Cursor reads try project, then org, then package scope; writes go to the most specific resolved scope.
  3. No legacy root checkpoint location is read.
- **Forbidden:** cursor or phase I/O that bypasses `IPackageAccess`.
- **Checked by:** `test:CheckpointingServiceTests.ReadCursorAsync_WhenActionQualifiedKeyIsMissing_DoesNotProbeLegacyRootKeys`, `test:LegacyCheckpointPrecedenceTests.ReadCursorAsync_ProjectScopedPrecedesLegacyRoot`, `test:PhaseTrackingServiceTests.WritePhaseRecordAsync_WithPackageBoundary_PersistsViaMetaRouting`
- **Source:** ADR-0003, ADR-0010, ADR-0019
- **See:** R-PKG-006, R-PKG-007, R-PKG-015, R-PKG-016
