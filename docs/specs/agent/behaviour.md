---
kind: behaviour
system: agent
prefix: AGT
---

# Agent runtime behaviour

### B-AGT-001: Plan tasks run in dependency order

A task runs only after every task in its `DependsOn` has completed.

- **Proven by:** `test:JobPlanOrchestratorTests.ImportAsync_WorkItemsDependsOnIdentities_WaitsForIdentities`
- **Seams:** S-AGT-001/G1
- **Rules:** R-AGT-009

### B-AGT-002: A failed or skipped dependency skips its dependants

When a dependency is `Failed` or `Skipped`, or its module is disabled, pending dependants are marked `Skipped` without running their handler.

- **Proven by:** `test:JobPlanOrchestratorTests.DispatchTasksAsync_SkippedDependency_SkipsDependentTaskWithoutInvokingHandler`, `test:JobPlanOrchestratorTests.ImportAsync_IdentitiesFails_WorkItemsSkipped`, `test:JobPlanOrchestratorTests.ImportAsync_DisabledDependency_DependentSkipped`
- **Seams:** S-AGT-001/G2

### B-AGT-003: A completed dependency on resume lets dependants run

On resume, a dependency already `Completed` in the persisted plan lets its pending dependants run, and only pending tasks execute.

- **Proven by:** `test:JobPlanOrchestratorTests.ImportAsync_PartialResume_CompletedDependencyAllowsDependentTaskToRun`, `test:JobPlanOrchestratorTests.ExportAsync_PartialResume_OnlyPendingTaskExecuted`
- **Seams:** S-AGT-001/G2
- **Rules:** R-CON-005

### B-AGT-004: Crash recovery resets running tasks

Loading a persisted plan resets `Running` tasks to `Pending`.

- **Proven by:** `test:JobPlanOrchestratorTests.LoadOrResetAsync_RunningTasksAreResetToPending`
- **Seams:** S-AGT-001/G3

### B-AGT-005: A failed task does not cancel its siblings

One task's failure leaves independent tasks in the same tier running to completion.

- **Proven by:** `test:JobPlanOrchestratorTests.ImportAsync_FailedTaskDoesNotCancelSiblings`
- **Seams:** S-AGT-001/G4

### B-AGT-006: Independent tasks run concurrently

Tasks whose dependencies are met run concurrently.

- **Proven by:** `test:JobPlanOrchestratorTests.ExportAsync_AllModulesEnabled_RunsConcurrently`
- **Seams:** S-AGT-001/G1

### B-AGT-007: The plan is persisted and a compatible plan is reused

Every status change is saved to the package plan, and `BuildAndSaveAsync` returns the persisted plan of the same kind with its statuses and rebuilds for a different kind.

- **Proven by:** `test:JobPlanOrchestratorTests.DispatchTasksAsync_WithPackageBoundary_PersistsPlanViaPackageMeta`, `test:JobExecutionPlanBuilderTests.BuildAndSaveAsync_PartiallyCompletedPlan_ReturnsExistingPlanWithMixedStatuses`, `test:JobExecutionPlanBuilderTests.BuildAndSaveAsync_ForKindMismatch_DeletesPlanAndBuildsFreshForRequestedKind`
- **Seams:** S-AGT-001/G1, S-AGT-002/G2

### B-AGT-008: Force-fresh discards the saved plan

A force-fresh run deletes the stored plan and rebuilds it with every task pending.

- **Proven by:** `test:JobPlanOrchestratorTests.ExportAsync_ForceFresh_DeletesPlanAndRebuildsWithAllTasksPending_AllModulesCalled`
- **Seams:** S-AGT-002
- **Rules:** R-PKG-014

### B-AGT-009: Plan tasks carry module dependencies

Import tasks depend on the tasks of the modules they declare (WorkItems on Identities and Nodes), and dependencies on disabled or unknown modules are omitted.

- **Proven by:** `test:JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_ImportPhase_WorkItemsDependsOnIdentitiesAndNodes`, `test:JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_DependencyOnDisabledModule_DependencyOmittedFromTask`, `test:JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_DependencyOnNonExistentModule_LogsWarningAndOmitsDependency`, `test:JobExecutionPlanBuilderTests.BuildPlanAsync_DisabledModule_DoesNotCreateTask`
- **Seams:** S-AGT-002/G1
- **Rules:** R-AGT-009

### B-AGT-010: A circular task dependency fails plan building

Plan building throws when task dependencies form a cycle.

- **Proven by:** `test:JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_CircularDependency_ThrowsInvalidOperationException`
- **Seams:** S-AGT-002

### B-AGT-011: Migrate plans export then import

A Migrate job's plan holds the export task set followed by the import task set.

- **Proven by:** `test:JobExecutionPlanBuilderTests.BuildPlanAsync_MigrateKind_ContainsOrderedExportThenImportTaskSets`
- **Seams:** S-AGT-002/G1
- **Rules:** R-PKG-016

### B-AGT-012: Export runs capture and analyse first

An export plan always runs its capture and analyse prerequisites before export tasks, even when the inventory marker exists.

- **Proven by:** `test:JobPlanOrchestratorTests.ExportAsync_WithCaptureAndAnalysePrerequisites_RunsThemBeforeExport`, `test:JobPlanOrchestratorTests.ExportAsync_WhenInventoryMarkerExists_DoesNotSkipPrerequisitesInExecutor`
- **Seams:** S-AGT-001

### B-AGT-013: Import runs Prepare first

An import job runs Prepare before the import phase unless the phase record marks Prepare complete.

- **Proven by:** `test:JobAgentWorkerDispatchTests.OnJobAsync_Import_RunsPrepareBeforeImportPhaseExecution`
- **Seams:** S-AGT-005
- **Rules:** R-PKG-016

### B-AGT-014: The task list is pushed before the job reports ready

The agent builds the plan and pushes the task list before emitting job-ready.

- **Proven by:** `test:JobAgentWorkerDispatchTests.OnJobAsync_Dependencies_EmitsJobReadyAfterPushingTaskList`
- **Seams:** S-AGT-002/G4, S-CP-001

### B-AGT-015: Runtime accessors expose only the active job

Accessors expose a value only between set and clear, are cleared when execution throws, and tools bind options from the active job's config.

- **Proven by:** `test:CurrentRuntimeContextAccessorsTests.CurrentJobEndpointAccessor_Clear_RemovesSourceAndTarget`, `test:CurrentRuntimeContextAccessorsTests.CurrentPackageConfigAccessor_SetThenClear_ExposesOnlyActiveConfiguration`, `test:JobAgentWorkerDispatchTests.OnJobAsync_WhenMigrationExecutionThrows_ClearsCurrentPackageConfigAccessor`, `test:ToolOptionsConfigurationTests.FieldTransformToolServices_BindOptions_FromCurrentPackageConfigAccessor`, `test:FieldTransformToolLifetimeTests.FieldTransformTool_FollowsCurrentPackageConfig_AcrossJobs`
- **Seams:** S-AGT-003/G2, S-AGT-003/G4

### B-AGT-016: Missing package config fails the job before modules run

An absent package config raises `PackageConfigNotFoundException`, signals a terminal failure and runs no module.

- **Proven by:** `test:PackageMigrationConfigLoaderTests.LoadAsync_WhenFileAbsent_ThrowsPackageConfigNotFoundException`, `test:JobAgentWorkerDispatchTests.OnJobAsync_WhenConfigAbsent_DoesNotExecuteModules`, `test:JobAgentWorkerDispatchTests.OnJobAsync_WhenConfigAbsent_SignalsFailTerminal`
- **Seams:** S-AGT-003/G3

### B-AGT-017: Capture tasks dispatch to the handler named in the task id

A capture task runs the handler whose name matches its id, and fails when none matches.

- **Proven by:** `test:JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_WorkitemsId_RoutesToWorkitemsHandler`, `test:JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_DependenciesId_RoutesToDependenciesHandler`, `test:JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_NoMatchingHandler_LogsErrorAndFailsTask`
- **Seams:** S-AGT-004

### B-AGT-018: Dependency analysis consumes per-project captures

Dependency capture writes a per-project file, and the analyser combines them into a CSV and a Mermaid flowchart that marks cross-organisation targets as external, failing if a capture is missing.

- **Proven by:** `test:DependencyAnalyserTests.DependencyCapture_WritesPerProjectCsvThatDependencyAnalyserConsumes`, `test:DependencyAnalyserTests.AnalyseAsync_WritesAnalysisDependenciesCsvAndMmd`, `test:DependencyAnalyserTests.AnalyseAsync_EC5_WhenPerProjectCsvAbsent_ThrowsAndDoesNotWriteConsolidatedOutput`, `test:TransitiveMermaidBuilderTests.Build_CrossOrgTarget_GetsExternalClass`
- **Seams:** S-AGT-006/G3
- **Rules:** R-AGT-024

### B-AGT-019: Analysers warn on empty output

An analyser that produces no rows or finds zero totals logs a warning.

- **Proven by:** `test:DependencyAnalyserTests.AnalyseAsync_LogsWarningWhenNoDependencyRows`, `test:InventoryAnalyserTests.AnalyseAsync_LogsWarningsForMissingModuleFilesAndZeroTotals`
- **Rules:** R-AGT-023

### B-AGT-020: Analyser context resolves endpoint pair, then organisations, then base

The plan builder gives an analyser the most specific context it implements.

- **Proven by:** `test:JobExecutionPlanBuilderContextResolutionTests.ResolveAnalyseContextForAnalyser_WhenBothInterfacesImplemented_PrefersEndpointPair`, `test:JobExecutionPlanBuilderContextResolutionTests.ResolveAnalyseContextForAnalyser_WhenOrganisationsAnalyser_ReturnsOrganisationsContext`
- **Seams:** S-AGT-002

### B-AGT-021: Inventory analysis consolidates module inventories

The inventory analyser writes root inventory artefacts from the per-module inventories.

- **Proven by:** `test:InventoryAnalyserTests.AnalyseAsync_WritesRootInventoryArtefactsWithContent`
- **Seams:** S-AGT-006/G3

### B-AGT-022: Inventory counts grow progressively

Work item counting yields a cumulative count per window and ends with a complete snapshot, without materialising all results.

- **Proven by:** `test:InventoryServiceTests.CountWorkItemsAsync_StreamsCumulativeCountAndFinalCompleteSnapshot`, `test:InventoryServiceTests.RunCaptureAsync_StreamsProgressWithoutMaterialisingAllResults`
- **Rules:** R-CON-004

### B-AGT-023: WIQL scope falls back to the platform default

An organisation's WIQL scope is the base discovery query, and a missing or empty one falls back to the platform default.

- **Proven by:** `test:InventoryServiceScopeTests.InventoryService_WiqlScope_UsesCustomQueryForDiscovery`, `test:InventoryServiceScopeTests.InventoryService_EmptyWiqlQuery_FallsBackToPlatformDefault`

### B-AGT-024: Package diagnostics are written at the agent's own level

The agent writes each log record at or above its own configured level into the package as one NDJSON line with timestamp, level, category and message, whatever level the control plane accepts.

- **Proven by:** `test:PackageDiagnosticsSinkTests.PackageLoggerProvider_WrittenRecords_ContainRequiredFields`, `test:PackageDiagnosticsSinkTests.PackageLoggerProvider_BelowMinimumLevel_RecordsAreDiscarded`, `test:PackageDiagnosticsSinkTests.PackageLoggerProvider_AgentAtDebug_WritesDebugAndAboveRegardlessOfControlPlaneLevel`
- **Rules:** R-PKG-013

### B-AGT-025: Package log failure never stops the run

When the package is unavailable for log writes, the logger does not throw and the migration continues.

- **Proven by:** `test:PackageDiagnosticsSinkTests.PackageLoggerProvider_PackageStoreUnavailable_DoesNotThrow`
- **Rules:** R-AGT-027

### B-AGT-026: One agent writes a package at a time

A second agent locking a package held by a live lock gets `PackageLockConflictException`, a stale lock is replaced, and disposing the lock removes it.

- **Proven by:** `test:ExclusivePackageLockTests.AcquireLockAsync_WhenLiveLockExists_SecondAgentReceivesPackageLockConflictException`, `test:ExclusivePackageLockTests.AcquireLockAsync_WhenStaleLockExists_StaleLockReplacedAndNewAgentAcquires`, `test:ExclusivePackageLockTests.AcquireLockAsync_WhenDisposed_LockFileNoLongerExists`
- **Seams:** S-PKG-001
- **Rules:** R-CON-002

### B-AGT-048: Work item processing records platform metrics

Processing a work item records attempted, completed, failed and retried counters, a duration histogram and an in-flight count that falls as items complete.

- **Proven by:** `test:PlatformMetricsTests.RecordWorkItemAttempted_EmitsCorrectInstrumentAndTags`, `test:ExportMetricsTests.Export_EmitsAttemptedCounter_WithExactCount`, `test:ExportMetricsTests.Export_EmitsRetriedCounter_OncePerRetry`, `test:PlatformMetricsTests.InFlightCounter_NetValue_DecreasesMonotonicallyAsItemsComplete`
- **Rules:** R-AGT-039

### B-AGT-049: Post-flight checks count correctness on a sample

Post-flight validation counts missing revisions and broken links on sampled items and emits nothing at sample rate zero.

- **Proven by:** `test:PostFlightCorrectnessMetricsTests.PostFlightValidation_FewerTargetRevisions_IncrementsRevisionsMissingCounter`, `test:PostFlightCorrectnessMetricsTests.PostFlightValidation_BrokenLinks_AreDetectedAndCounted`, `test:PostFlightCorrectnessMetricsTests.PostFlightValidation_SampleRateZero_EmitsNoCorrectnessMetrics`
- **Rules:** R-AGT-039

### B-AGT-050: Idempotency counters exist from start-up

The duplicate, changed-on-rerun and resume counters are registered at start-up, so dashboards show zero rather than a missing series.

- **Proven by:** `test:PlatformMetricsTests.IdempotencyCounters_AreRegisteredAtStartup`
- **Rules:** R-AGT-039