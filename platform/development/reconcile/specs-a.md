# Reconcile: old feature specs, first half (specs/001 to specs/020)

Scope: the first 22 folders under `specs/`, sorted by name. Unit of work is each functional requirement (FR) or acceptance scenario, summarised per folder. Verdicts: **B** (still true and proven by a test that exists, so it becomes a B- entry), **backlog** (still true or wanted, but no proving test was found), **R** (a rule that is not in the guardrails), **drop** (archived: done, overtaken by an ADR, a ruling, a later spec, or implementation-detail/process text).

Every named test was checked by listing the public test methods in its file under `tests/` on HEAD. Endpoints were checked against `src/DevOpsMigrationPlatform.ControlPlane/Controllers/*` (only `POST /workers/{workerId}/events` ingests, ADR-0020; `GET /jobs/{jobId}/progress`, `/diagnostics` and `/telemetry` exist).

B- numbering starts at 101 per system, so it does not clash with the other half (501+).

## 1. Coverage table

| # | Folder | FR / scenarios | B | backlog | R | drop |
|---|---|---|---|---|---|---|
| 1 | 001-let-there-be-light | 0 FR (bootstrap narrative) | 0 | 0 | 0 | all |
| 2 | 002-otel-observability-phase2 | 20 FR / 19 SC | 3 | 1 | 0 | 16 |
| 3 | 003-inventory-workitems | 16 FR / 18 SC | 6 | 2 | 0 | 8 |
| 4 | 004-5-simulate-migration-data | 0 FR (narrative, superseded by 008/017) | 0 | 0 | 0 | all |
| 5 | 004-fix-cli-architecture | 0 FR / 10 SC (refactor) | 0 | 0 | 0 | all |
| 6 | 005-system-inventory-tests | 12 FR / 8 SC | 2 | 0 | 0 | 10 |
| 7 | 006-ado-workitems-export | 25 FR / 14 SC | 6 | 2 | 0 | 17 |
| 8 | 007-observability-logging | 30 FR / 23 SC | 10 | 2 | 1 | 17 |
| 9 | 008-simulated-data-source | 14 FR / 13 SC | 4 | 2 | 0 | 8 |
| 10 | 008-tui-job-dashboard | 17 FR / 20 SC | 8 | 2 | 0 | 7 |
| 11 | 009-resumable-export-import | 13 FR / 11 SC | 6 | 3 | 0 | 4 |
| 12 | 010-workitem-comments-images | 17 FR / 10 SC | 3 | 6 | 0 | 8 |
| 13 | 011-inline-comment-fetching | 0 FR (design/analysis docs) | 0 | 0 | 0 | all |
| 14 | 012-discovery-dependencies | 19 FR / 13 SC | 4 | 4 | 0 | 11 |
| 15 | 013-ado-workitems-import | 23 FR / 22 SC | 9 | 2 | 0 | 12 |
| 16 | 014-field-filter-scope | 16 FR / 11 SC | 6 | 2 | 0 | 8 |
| 17 | 015-work-item-scoped-fetch | 14 FR / 8 SC | 4 | 0 | 1 | 9 |
| 18 | 016-organisation-endpoint | 10 FR / 6 SC | 0 | 0 | 0 | 10 |
| 19 | 017-simulated-infrastructure | 28 FR / 16 SC | 4 | 3 | 1 | 20 |
| 20 | 018-workitem-otel-metrics | 36 FR / 11 SC | 5 | 2 | 1 | 28 |
| 21 | 019-workitem-idmap-sync | 17 FR / 16 SC | 6 | 2 | 0 | 9 |
| 22 | 020-resumable-batching-cursor | 15 FR / 8 SC | 6 | 2 | 0 | 7 |
| | **Total (FR)** | **~395 FR** | **102 FR -> 58 B entries** | **39** | **4** | **~250** |

Several FRs collapse into one B- entry, so B entries (58) are fewer than B-verdict FRs.

## 2. Statement table (per folder, per FR group)

Column "target" names the proposed entry and file. File paths: `docs/specs/<system>/behaviours.md`, `docs/specs/<system>/rules.md`.

### 001-let-there-be-light, 004-5-simulate-migration-data, 004-fix-cli-architecture, 011-inline-comment-fetching
| statement | verdict | evidence |
|---|---|---|
| Whole folder: bootstrap narrative / refactor plans / analysis reports (011 ANALYSIS_REPORT, SOLID_COMPLIANCE_CHECKLIST etc.) | drop | No FRs; content delivered or superseded by 008-simulated-data-source, 017, 010. Process/design-log content belongs to speckit history. |

### 002-otel-observability-phase2
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-001..005 | CLI ActivitySource + OTel SDK + Azure Monitor exporter + per-command spans + flush on exit | B (001,004 only) / drop rest | `ActivitySourceRegistrationTests.AllWellKnownSources_AreDeclaredAsConstants`, `.ActivityTags_CanCarryJobIdAndModule` -> B-PLT-101. FR-002/003/005 are wiring detail, drop. |
| FR-006..008, FR-012 | ControlPlaneProgressSink POSTs to `/agents/lease/{leaseId}/progress` | drop | ADR-0020; `ControlPlane/AGENTS.md:9` says legacy lease routes deleted. |
| FR-009, FR-013 | bounded per-job buffer; `job-ended` terminal SSE event | B | `DiagnosticLogStoreTests.Add_WhenSafetyCapReached_RetainsExistingAndDiscardsFurtherRecords`, `.Subscribe_WhenJobAlreadyCompleted_CompletesSubscriberImmediately` -> B-CP-101, B-CP-102 |
| FR-010, 011, 014..017 | `GET /jobs/{id}/logs`, `migrate logs` | drop | Renamed by 007 FR-013/015 to `/progress` + `manage progress`; `ProgressController.cs:57`. `MigrateLogsDslTests` still exists and tests the old name -> open question Q3. |
| FR-018..020 | TUI subscribes to SSE, back-off, metrics poll | merge -> 008-tui entries B-CLI-110..112 | |

### 003-inventory-workitems
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-001, 002, 010 | `discovery inventory --config`, validation, non-zero exit on auth failure | B | `DiscoveryInventoryTests.DiscoveryInventory_InvalidPat_ExitsWithNonZeroCodeAndErrorMessage` -> B-CLI-101 |
| FR-005, 006 | windowed counting under 20k WIQL limit, walk backward, halve on overflow | B | `WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_WindowAtLimit_HalvesAndRetries_NoYieldForOversizeWindow`, `.EnumerateWindowsAsync_WindowsWalkBackward_EndEqualsStartOfPrevious` -> B-CNX-101 |
| FR-007 | progressive partial totals | B | `InventoryServiceTests.CountWorkItemsAsync_StreamsCumulativeCountAndFinalCompleteSnapshot` -> B-MOD-101 |
| FR-008 | live table per project | B | `DiscoveryInventoryTests.DiscoveryInventory_LiveTable_AppearsImmediatelyAndUpdatesPerProject`, `.DiscoveryInventory_Table_ShowsAllExpectedColumns` -> B-CLI-102 |
| FR-009 | CSV summary written to output dir | B | `DiscoveryInventoryTests.DiscoveryInventory_Completion_CsvSavedToOutputDirectory`, `.DiscoveryInventory_ZeroProjects_CompletesCleanlyWithEmptyCsv` -> B-CLI-103 |
| FR-015 | token resolution `env:` prefix | B | `TokenResolverTests.Resolve_EnvVarPrefix_ReturnsEnvVarValue`, `.Resolve_EnvVarPrefix_UnsetVariable_Throws` -> B-PLT-102 |
| FR-011 | inventory submits no job, writes no package | drop | Overtaken: inventory now runs as a job and writes inventory artefacts (`SimulatedMigrationCommandTests.Queue_Inventory_Sim_WritesInventoryArtefacts`). |
| FR-013, 014, 016 | Mode 2 organisations, enumerate all projects, `--all-projects` Mode-1 only | backlog (013/014) / drop (016) | No direct test found for "absent projects -> enumerate all"; Mode-1/`--all-projects` config shape retired. |
| FR-003, 004, 012 | ADO direct vs TFS subprocess, NDJSON over stdout | drop | Implementation detail; TFS path is now `TfsJobAgentWorker` (ADR-0018). |

### 005-system-inventory-tests
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-001..003, 010 | system tests read org/PAT from env, run locally and in CI | B | `SystemTestLocalExecutionTests.ValidEnvConfiguration_ConnectivitySucceeds`, `SystemTestCiExecutionTests.CiExecution_ValidSecrets_ConnectivitySucceedsAndOrgUrlPresent` -> B-PLT-103 |
| FR-004 | skip with `Assert.Inconclusive` when env missing | drop | Contradicts `.agents/20-guardrails/workflow/testing-rules.md:75`; code now fails: `SystemTestLocalExecutionTests.MissingEnvVars_FailIfNotConfigured_ThrowsWithClearMessage` -> folded into B-PLT-103. |
| FR-012 | clean up temp resources | B | `SystemTestLocalExecutionTests.ArtifactCleanup_NoArtifactsPersistAfterDisposal` -> B-PLT-104 |
| FR-005..009, 011 | docs, DI, category name | drop | Process/test-taxonomy rules already in guardrails (Touch = Tag). |

### 006-ado-workitems-export
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-003 | canonical folder `WorkItems/yyyy-MM-dd/<ticks>-<id>-<rev>/revision.json` | B | `WorkItemExportOrchestratorTests.BuildFolderPath_ProducesCanonicalFormat`, `.ExportAsync_SerialisesFull_WorkItemRevision_NotJustMetadata` -> B-MOD-102 |
| FR-004, 005 | attachments written before cursor advances | B | `WorkItemExportOrchestratorTests.ExportAsync_CursorWrittenAfterAttachments` -> B-MOD-103 |
| FR-004a | delta attachment detection | B | `.ExportAsync_DeltaDetection_SkipsSameUrlOnAdjacentRevisions`, `.ExportAsync_DeltaDetection_DownloadsDifferentUrls` -> B-MOD-104 |
| FR-006 | resume from cursor, skip exported | B | `.ExportAsync_WhenCursorSet_SkipsAlreadyExportedRevisions`, `.ExportAsync_WhenCursorSet_OutOfOrderDelivery_DoesNotSkipUnexportedOlderItems` -> B-MOD-105 |
| FR-007 | progress per work item | B | `.ExportAsync_EmitsProgressPerWorkItem` -> B-MOD-106 |
| FR-020a | exhausted attachment retries count as failed, export continues | B | `.ExportAsync_AttachmentFailure_IncrementsFailedCounter` -> B-MOD-107 |
| FR-020 | retry with back-off on 5xx/408/429 | B | `RetryPolicyTests.HttpRetryPolicy_RetriesThreeTimes_WhenConsecutive5xx`, `.SdkRetryPolicy_Throws_AfterExhaustingRetries` -> B-CNX-102 (max retries differ from spec's 8: Q5) |
| FR-018, 019 | stream attachment without buffering; SHA-256 | backlog | No test proving non-buffering or hash found. |
| FR-001 | ImportAsync throws NotImplemented | drop | Overtaken by 013. |
| FR-008 | writes only via IArtefactStore | drop (merge) | Seam is `IPackageAccess` now; covered by package seam entries in other areas. |
| FR-002, 009..017, 021, 022 | SDK mapping, namespaces, WIQL param paths | drop | Implementation detail; FR-015 lazy stream and FR-016 cancellation are Constitution 4 / coding standards. |

### 007-observability-logging
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-001..003 | agent writes NDJSON diagnostics into package, required fields, min level | B | `PackageDiagnosticsSinkTests.PackageLoggerProvider_WrittenRecords_ContainRequiredFields`, `.PackageLoggerProvider_BelowMinimumLevel_RecordsAreDiscarded` -> B-AGT-101 |
| FR-005 | package sink failures never halt migration | B | `PackageDiagnosticsSinkTests.PackageLoggerProvider_PackageStoreUnavailable_DoesNotThrow` -> B-AGT-102 |
| FR-006 | progress appended as JSON lines to the run log | B | `PackageLogAppendTests.AppendLogAsync_ProgressStream_AppendsToProgressRunLog` -> B-PKG-101 |
| FR-010, 012, 029 | CP diagnostics buffer, level filter, deployment floor | B | `DiagnosticLogStoreTests.GetSnapshot_WhenLevelFilterIsProvided_ReturnsRecordsAtOrAboveRequestedLevel`, `.Add_WhenRecordIsBelowDeploymentMinimumLevel_DiscardsRecordBeforeBuffering` -> B-CP-103 |
| FR-011 | snapshot + live follow of diagnostics | B | `DiagnosticLogStoreTests.Subscribe_WhenRecordIsAdded_NotifiesLiveSubscriberWithoutPollingSnapshot` -> B-CP-104 |
| FR-016, 017 | `/logs/download?type=` reads package log | B | `PackageLogDownloadDslTests.DownloadProgressLog_WhenFileExists_ReturnsContentsWithNdjsonContentType`, `.DownloadDiagnosticsLog_WhenFileAbsent_ReturnsNullIndicating404` -> B-CP-105 (blob URI half: backlog) |
| FR-015 | `manage progress` / `manage diagnostics` | B | `ManageProgressCommandTests.ManageProgressCommand_SystemTest_AfterExport_ExitsZero_AndShowsProgressEvents`, `ManageDiagnosticsCommandTests.ManageDiagnosticsCommand_SystemTest_AfterExport_ExitsZero_AndShowsDiagnosticOutput` -> B-CLI-104 |
| FR-021, 022 | `export --level` default Information, invalid rejected | B | `ExportDefaultLogLevelTests.ExportCommand_DefaultLevel_WritesOnlyInformationAndAbove`, `ExportCommandFollowTests.ExportCommand_WithInvalidLevel_FailsValidation` -> B-CLI-105 |
| FR-024, 030 | standalone implies follow; CP floor = operator level | B | `ExportStandaloneImpliesFollowTests.StandaloneMode_ImpliesFollow_DiagnosticsStreamToConsole`, `DiagnosticLogStoreTests.StandaloneMode_OperatorLevelInformation_ControlPlaneAcceptsInformationAndAbove` -> B-CLI-106 |
| FR-025 | remote without follow prints jobId and exits | B | `ExportRemoteNoFollowTests.ExportWithoutFollow_RemoteMode_PrintsJobIdAndExitsImmediately` -> B-CLI-107 |
| FR-026 | Ctrl+C detaches without cancelling the job | B | `ExportFollowDetachTests.Follow_CtrlC_DetachesWithoutCancellingJob` -> B-CLI-108 |
| FR-028 | agent level independent of CP level | B | `PackageDiagnosticsSinkTests.PackageLoggerProvider_AgentAtDebug_WritesDebugAndAboveRegardlessOfControlPlaneLevel` -> B-AGT-103 |
| FR-004, 007 | bounded channel, drop-oldest | R | Not in guardrails. -> R-AGT-101 (checked by review; no test found for drop-oldest: Q6) |
| FR-027 | follow ends with summary on terminal state | backlog | No test asserting the printed summary. |
| FR-009, 014 | push via `/agents/lease/{leaseId}/progress` | drop | ADR-0020. |
| FR-013 | rename `/logs` -> `/progress` | drop | Done (`ProgressController.cs:57`); history. |
| FR-018..020, 023 | TUI diagnostics panel | merge -> B-CLI-113 | |
| FR-008 | DI not internal construction | drop | Coding standard. |

### 008-simulated-data-source
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-001, 002, 010 | `Simulated` source and target, full migrate run | B | `SimulatedMigrationCommandTests.Queue_Migrate_Sim_ProducesPackageWithRevisions`, `.Queue_Import_Sim_AcceptsWorkItems` -> B-CNX-103 |
| FR-003 | deterministic for same seed | B | `SimulatedWorkItemRevisionSourceTests.GetRevisionsAsync_RevisionsAreDeterministic` -> B-CNX-104 |
| FR-006 | simulated inventory | B | `SimulatedMigrationCommandTests.Queue_Inventory_Sim_WritesInventoryArtefacts` -> B-CNX-105 |
| FR-008, 009 | target tracks without external writes; progress per item | B | `SimulatedImportTests.ImportAsync_EmitsOneProgressEvent_PerWorkItem`, `SimulatedWorkItemTargetTests.CreateWorkItemAsync_AssignsSequentialIds` -> B-CNX-106 |
| FR-011 | auto seed logged and recorded | backlog | No test found. |
| FR-012 | optional dimensions (projects, types) | backlog | Partially: `SimulatedProjectDiscoveryServiceTests.DiscoverProjectsAsync_GeneratorWithProjects_ReturnsProjectList` (folded into B-CNX-105); type distribution unproven. |
| FR-004, 005, 007, 013, 014 | min count, schema, storage, scenarios, system test | drop | Constitution/guardrail duplicates or process. |

### 008-tui-job-dashboard
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-002, 003 | job list table, auto-refresh within 10 s | B | `TuiJobList_DslTests.TuiJobListView_WhenControlPlaneReachable_DisplaysTableWithJobColumns`, `.TuiJobListView_WhenJobsChange_ListRefreshesWithinTenSeconds` -> B-CLI-109 |
| FR-005 | log panel live progress | B | `TuiJobDetail_LiveDataStreaming_DslTests.TuiJobDetail_WhenProgressEventPushed_LogViewUpdatesWithoutOperatorAction` -> B-CLI-110 |
| FR-006 | metrics panel polls telemetry | B | `TuiJobDetail_LiveDataStreaming_DslTests.TuiJobDetail_WhenPollingIntervalElapses_MetricsPanelRefreshesFromTelemetryEndpointForSelectedJob` -> B-CLI-111 |
| FR-008, 009 | SSE reconnect with back-off; cancel on deselect | B | `.TuiJobDetail_WhenSseConnectionDrops_LogViewReconnectsWithExponentialBackOff`, `.TuiJobDetail_WhenJobDeselected_AllSseSubscriptionsAreCancelledAndNoEventsDelivered` -> B-CLI-112 |
| FR-007 | diagnostics mode with level token | B | `TuiLogView_DiagnosticsToggle_DslTests.TuiLogView_WhenTabPressedInProgressMode_SwitchesToDiagnosticsModeAndStreamsDiagnostics`, `.TuiLogView_WhenDiagnosticWarningRecordPushed_LineAppearsWithLevelToken` -> B-CLI-113 |
| FR-010, 016 | `--job` jumps to the job | B | `TuiDirectJump_DslTests.TuiDirectJump_WhenJobFlagProvided_JobRowIsPreSelectedAndPanelsPopulatedOnLaunch`, `.TuiDirectJump_WhenJobIdIsUnknown_TuiExitsWithClearErrorMessage` -> B-CLI-114 |
| FR-011 | TUI is a viewer; unreachable CP -> actionable error | B | `TuiJobList_DslTests.TuiCommand_WhenControlPlaneUnreachable_ExitsWithActionableErrorShowingUrl` -> B-CLI-115 |
| FR-012, 013 | submit prints Job ID and CP URL on separate lines | B | `PrintJobSubmittedTests.PrintJobSubmitted_WritesJobIdLine`, `.PrintJobSubmitted_WritesControlPlaneUrlLine`, `.SubmissionFailure_ShowsAttemptedUrl_InErrorOutput` -> B-CLI-116 |
| FR-017 | Queued -> Leased -> Running -> Completed/Failed | B | `JobStoreStateTests.Enqueue_SetsInitialStateToQueued`, `.SetState_Leased_TransitionsFromQueued`, `.SetState_Completed_TransitionsFromRunning` -> B-CP-106 |
| FR-014, 015 | forwards auth credential; terminal marker stops reconnect | backlog | No test found. |
| FR-001 | Terminal.Gui only | drop | Already `.agents/20-guardrails/core/coding-standards.md:38`. |
| FR-004 | single-screen layout | drop | UI detail. |

### 009-resumable-export-import
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-001, 002 | export resumes from cursor | merge -> B-MOD-105 | |
| FR-003 | import skips folders at or before cursor | B | `ImportResumeDecisionResolverTests.Resolve_FolderBeforeLastProcessed_Skips`, `RerunDeltaImportTests.ImportAsync_SkipsCompletedFolders_WhenResumingFromCursor` -> B-MOD-108 |
| FR-004 | resume partial folder at next stage | B | `ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageAppliedFields_ResumesAtAppliedLinks`, `WorkItemRevisionStagePipelineTests.ShouldRunStage_ResumeAtAppliedLinks_SkipsCreatedOrUpdatedAndAppliedFields` -> B-MOD-109 |
| FR-005 | idmap prevents duplicate creation on resume | B | `PreventDuplicateWorkItemsTests.ProcessAsync_SkipsCreation_WhenValidMappingExists` -> B-MOD-110 |
| FR-006 | attachment record prevents re-upload | B | `AttachmentReplayServiceTests.ReplayAsync_UploadsUnmappedAttachment_AndPersistsMapping`, `SqliteIdMapStoreTests.SetAttachmentMappingAsync_ThenGet_ReturnsAttachmentId` -> B-MOD-111 |
| FR-007 | forced fresh start deletes cursor, keeps idmap | B | `RerunDeltaImportTests.ImportAsync_DeletesCursorButPreservesIdMap_WhenForceFreshMode` -> B-MOD-112 |
| FR-009 | independent per-module cursors | B | `CursorResumeDslTests.WriteCursorAsync_MultipleModules_MaintainIndependentCursors` -> B-PKG-102 |
| FR-013 | reject concurrent writer on same package | B | `ExclusivePackageLockTests.AcquireLockAsync_WhenLiveLockExists_SecondAgentReceivesPackageLockConflictException`, `.AcquireLockAsync_WhenStaleLockExists_StaleLockReplacedAndNewAgentAcquires` -> B-AGT-104 |
| FR-008 | Both mode tracks phases independently | backlog | `PhaseTrackingServiceTests` covers persistence only. |
| FR-011 | resume emits observable event | backlog | `WorkItemExportOrchestratorTests.FastForward_EmitsTaskCompletedCount_OnResumingSkipEvent` is close but not the stated event. |
| FR-012 | resume never overwrites earlier files | backlog | No direct test. |
| FR-010 | export cursor schema shape | drop | Detail. |

### 010-workitem-comments-images
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-005, 009, 010 | HTML img from source org downloaded beside parent, URL rewritten | B | `EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_WhenAdoImageUrl_DownloadsAndRewritesSrc` -> B-MOD-113 |
| FR-006 | Markdown images | B | `.ExportImagesFromMarkdownAsync_WhenMarkdownImageUrl_RewritesToLocalFilename` -> B-MOD-113 |
| FR-012 | inaccessible image keeps original URL, export continues | B | `.ExportImagesFromHtmlAsync_When404_PreservesUrlAndContinues` -> B-MOD-114 |
| FR-013 | same URL downloaded once per parent | B | `.ExportImagesFromHtmlAsync_WhenSameUrlTwice_DownloadsOnce` -> B-MOD-115 |
| FR-001..004 | comments exported per folder, cursor | backlog | No export-side comment folder test found (only `WorkItemsOrchestratorExportTests.ExportAsync_WhenCommentsDisabled_CommentsExtensionIsNotEnabled`). |
| FR-007, 008 | images in comment text | backlog | |
| FR-011 | foreign-org images not downloaded + warning | backlog | |
| FR-015 | deleted comments excluded by default | backlog (export side); import side proven by `ImportCommentsTests.ImportAsync_DoesNotCreateComment_WhenCommentIsDeleted` -> B-MOD-118 | |
| FR-016 | every comment version stored | backlog | |
| FR-014, 017 | service names; no MIME restriction | drop | Implementation detail. |

### 012-discovery-dependencies
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-005, 009 | CSV to cwd by default or `--output` | B | `DiscoveryDependenciesTests.CliCommand_DiscoveryDependencies_WritesDefaultCsvToCurrentDirectory`, `.CliCommand_DiscoveryDependencies_CustomOutputPath_WritesToSpecifiedPath` -> B-CLI-117 |
| FR-008 | no external links -> header-only CSV | B | `.CliCommand_DiscoveryDependencies_NoExternalLinks_WritesHeaderOnlyCsv` -> B-CLI-118 |
| FR-004 | cross-org links flagged | B | `.CliCommand_DiscoveryDependencies_CrossOrgLinks_ShowsWarningAndActionRequired` -> B-CLI-119 |
| FR-015, 017 | project dependency CSV and Mermaid diagram | B | `DependencyAnalyserTests.AnalyseAsync_WritesAnalysisDependenciesCsvAndMmd`, `TransitiveMermaidBuilderTests.Build_OutputStartsWithFlowchartLR`, `.Build_CrossOrgTarget_GetsExternalClass` -> B-MOD-116 |
| FR-010 | inaccessible targets still recorded | backlog | `TransitiveMermaidBuilderTests.Build_UnresolvedTarget_GetsUnresolvedClass` covers diagram only. |
| FR-011, 012, 016 | `--wiql`, maxConcurrency, GroupId | backlog | No test found. |
| FR-001..003, 006, 007, 013, 014, 018, 019 | command layout, columns, TFS subprocess, in-memory aggregation | drop | Detail / overtaken (ADR-0018 agents). |

### 013-ado-workitems-import
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-002, 003 | stream folders in lexicographic order through ordered stages | B | `StreamingImportReplayTests.ImportAsync_ProcessesEachRevision_InLexicographicFolderOrder`, `WorkItemRevisionStagePipelineTests.StageNames_ContainsFiveStagesInExecutionOrder` -> B-MOD-117 (now 5 stages incl. AppliedComments: correct wording) |
| FR-004, 006 | create and apply fields on target | B | `StreamingImportReplayTests.ImportAsync_AppliesTitleStateAndAssignedTo_FromRevisionJson`, `.ImportAsync_CallsOnlyTargetApi_NeverSourceApi` -> B-MOD-117 |
| FR-005, 019 | idmap.db SQLite | B | `SqliteIdMapStoreTests.InitializeAsync_CreatesTablesIfNotExists`, `.SetWorkItemMappingAsync_ThenGet_ReturnsTargetId` -> B-PKG-103 |
| FR-008 | attachments uploaded | B | `StreamingImportReplayTests.ImportAsync_UploadsAttachment_WhenRevisionFolderContainsAttachmentFile` -> B-MOD-111 |
| FR-011, 012 | comment folders and inline comments created | B | `ImportCommentsTests.ImportAsync_CreatesComment_WhenCommentFolderPresentAndExtensionEnabled`, `.ImportAsync_CreatesInlineComment_WhenRevisionFolderContainsNonDeletedComment` -> B-MOD-118 |
| FR-013 | embedded images uploaded and URLs rewritten | B | `ImportEmbeddedImagesTests.ProcessAsync_UploadsImageAndRewritesUrl_WhenEmbeddedImagesExtensionEnabled` -> B-MOD-119 |
| FR-016 | extension flags respected | B | `ImportCommentsTests.ImportAsync_SkipsCommentFolders_WhenCommentsExtensionDisabled`, `ImportEmbeddedImagesTests.ProcessAsync_SkipsUploadAndPreservesOriginalUrl_WhenEmbeddedImagesExtensionDisabled` -> B-MOD-120 |
| FR-020..023 | resolution strategies TargetField / TargetHyperlink / fallback | B | `WorkItemResolutionStrategiesTests.ImportAsync_CallsSeedAsync_AndSkipsCreation_WhenTargetFieldStrategySeededMapping`, `.ImportAsync_CallsSeedAsync_AndSkipsCreation_WhenTargetHyperlinkStrategySeededMapping` -> B-MOD-121 |
| FR-015 | idempotent re-run | merge -> B-MOD-110, B-MOD-112 | |
| FR-007 | links created, existing skipped | backlog | No link-skip test found. |
| FR-014 | progress per folder | backlog | Only simulated per-item test. |
| FR-001, 009, 010, 017, 018 | replace stubs, service seams, channel attribute | drop | Done / seam rules elsewhere. |

### 014-field-filter-scope
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-001, 003, 004 | include/exclude filter, AND logic, absent-field semantics | B | `WorkItemFieldFilterEvaluatorTests.PassesFilters_AndSemantics_OneFailsReturnsFalse`, `.PassesFilters_Regex_MissingField_ReturnsFalse`, `.PassesFilters_NotRegex_MissingField_ReturnsTrue` -> B-MOD-122 |
| FR-007, 008 | wiql scope as base query; default fallback | B | `InventoryServiceScopeTests.InventoryService_WiqlScope_UsesCustomQueryForDiscovery`, `.InventoryService_NoWiqlScope_UsesPlatformDefaultQuery`, `.InventoryService_EmptyWiqlQuery_FallsBackToPlatformDefault` -> B-MOD-123 |
| FR-009, 010 | filter applies in inventory and export | B | `InventoryServiceScopeTests.InventoryService_FilterScope_CountsOnlyMatchingWorkItems`, `WorkItemExportOrchestratorTests.ExportAsync_WithFilterAndMatchingItems_OnlyExportsMatchingWorkItems` -> B-MOD-124 |
| FR-012 | import filter uses last revision | B | `FilterScopeImportTests.ImportAsync_EvaluatesLastRevisionOnly_WhenFilteringWorkItems` -> B-MOD-125 |
| FR-013 | zero matches completes successfully | B | `FilterScopeImportTests.ImportAsync_CompletesSuccessfully_WhenZeroWorkItemsPassFilter` -> B-MOD-126 |
| FR-005, 005a | invalid regex fails at startup; 2 s regex timeout | backlog | No test found. |
| FR-011 | skipped item diagnostic detail by level | backlog (weak: `FilterScopeImportTests.ImportAsync_CompletesWithoutError_WhenSkippedItemHasDiagnosticEntry` does not assert content) | |
| FR-002, 006, 006a, 014 | pre-filter pass mechanics, config types, no version bump | drop | Detail / history. |

### 015-work-item-scoped-fetch
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-003, 004 | fetch streams per batch; filters applied in-process | B | `AzureDevOpsWorkItemFetchServiceTests.FetchAsync_TwoWindows_StreamsItemsPerBatch`, `TfsWorkItemFetchServiceTests.TfsWorkItemFetchService_FilterExclusion_OnlyMatchingTypeYielded` -> B-CNX-107 |
| FR-007 | only declared fields fetched | B | `AzureDevOpsWorkItemFetchServiceTests.FetchAsync_FieldProjection_PassedToGetWorkItemsAsync`, `TfsWorkItemFetchServiceTests.TfsWorkItemFetchService_FieldProjection_OnlyRequestedFieldsIncluded` -> B-CNX-108 |
| FR-013 | never expands relations | B | `AzureDevOpsWorkItemFetchServiceTests.FetchAsync_NeverPassesRelationsExpand_ToGetWorkItemsAsync` -> B-CNX-109 |
| FR-014 | cancellation propagated | B | `.FetchAsync_CancellationToken_Propagated` -> B-CNX-110 |
| FR-008 | TFS implementation is real, not throwing | R | Already Constitution 10; -> merge into CON (no new entry). Counted R for traceability: R-CNX-101 merge target CON-010. |
| FR-001, 002, 005, 006, 009..012 | interface placement, refactors of callers | drop | Done / detail. |

### 016-organisation-endpoint
| FR | statement | verdict | evidence |
|---|---|---|---|
| FR-001..010 | rename types, add `OrganisationEndpoint` to Abstractions | drop | Overtaken by 017 FR-006 (moved into Infrastructure.AzureDevOps) and polymorphic `MigrationEndpointOptions`. |

### 017-simulated-infrastructure
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-004, 005 | registry-driven polymorphic endpoint options; unknown type fails clearly | B | `PolymorphicEndpointOptionsConverterTests.Deserialize_UnknownType_ExceptionMessageContainsDiscriminatorValue`, `.Deserialize_Simulated_ReturnsSimulatedEndpointOptions`, `EndpointOptionsTypeRegistryTests.Register_DuplicateKeyWithDifferentType_ThrowsInvalidOperationException` -> B-PLT-105 |
| FR-015 | simulated source streams lazily | B | `SimulatedWorkItemRevisionSourceTests.GetRevisionsAsync_CancellationToken_StopsStream`, `.GetRevisionsAsync_StreamsExpectedCount` -> B-CNX-104 |
| FR-019 | simulated resolution strategy is null strategy | B | `SimulatedResolutionStrategyFactoryTests.CreateAsync_WhenStrategyIsEmpty_ReturnsNullResolutionStrategy` -> B-CNX-111 |
| FR-021 | simulated project discovery from generator | B | `SimulatedProjectDiscoveryServiceTests.DiscoverProjectsAsync_GeneratorWithProjects_ReturnsProjectList` -> B-CNX-105 |
| FR-003, 006, 010, 011, 012, 013 | connector-specific types stay in connector assemblies; modules pass options through untouched; no cross-connector routing | R | Partly in ADR-0017 one-seam; the "module never reads connector fields" rule is not stated in guardrails. -> R-MOD-101. Checked by `AdoBoundaryIsolationTests` (exists; methods not individually verified: Q7). |
| FR-022, 023, 025 | deterministic counts, attachment bytes, comments | backlog | No test found by name. |
| FR-001, 002, 007..009, 014, 016..018, 020, 024, 026..028 | type shapes, DI keys, file moves, scenarios, launch profiles | drop | Detail / process. |

### 018-workitem-otel-metrics
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-001..003 | dot-separated `migration.` names, unique | R | Not in guardrails. -> R-PLT-101, checked by `WellKnownMetricNamesTests.AllConstants_StartWithPlatformPrefix`, `.AllConstants_UseDotSeparatedHierarchy`, `.AllConstants_DoNotUseUnderscoresAsHierarchySeparators`, `.AllConstants_AreUnique` |
| FR-007..016, 030 | attempted/completed/failed/retried counters, histograms, in-flight | B | `PlatformMetricsTests.RecordWorkItemAttempted_EmitsCorrectInstrumentAndTags`, `ExportMetricsTests.Export_EmitsAttemptedCounter_WithExactCount`, `.Export_EmitsRetriedCounter_OncePerRetry`, `.Export_EmitsDurationHistogram`, `PlatformMetricsTests.InFlightCounter_NetValue_DecreasesMonotonicallyAsItemsComplete` -> B-PLT-106 |
| FR-020..024 | correctness metrics only in post-flight, respect sampleRate | B | `PostFlightCorrectnessMetricsTests.PostFlightValidation_FewerTargetRevisions_IncrementsRevisionsMissingCounter`, `.PostFlightValidation_BrokenLinks_AreDetectedAndCounted`, `.PostFlightValidation_SampleRateZero_EmitsNoCorrectnessMetrics` -> B-PLT-107 |
| FR-025..029 | idempotency counters registered | B | `PlatformMetricsTests.IdempotencyCounters_AreRegisteredAtStartup` -> B-PLT-108 |
| FR-032, 033 | MetricSnapshot nullable optional fields round-trip | B | `MetricSnapshotSerializationTests.RoundTrip_NullOptionalProperties_SerializesCorrectly` -> B-CP-107 |
| FR-006 | no high-cardinality tags | backlog (as rule; no test) -> Q8 | |
| FR-004 | mandatory tags job.id, operation | backlog | Only attempted counter tags tested. |
| rest (FR-005, 017..019 duplicates, 031, 034..036) | meter name, queue gauge, interface placement | drop | Detail. |

### 019-workitem-idmap-sync
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-002, 003 | check map before create; record after create | B | `PreventDuplicateWorkItemsTests.ProcessAsync_CreatesNewWorkItemAndRecordsMapping_WhenNoMappingExists`, `.ProcessAsync_SkipsCreation_WhenValidMappingExists` -> B-MOD-110 |
| FR-004 | provenance marker written after create | B | `WorkItemResolutionStrategiesTests.ImportAsync_WritesProvenance_AfterNewWorkItemCreated` -> B-MOD-127 |
| FR-005, 007 | rebuild map from provenance, never overwrite | B | `RebuildIdMapFromTargetTests.ImportAsync_SeedsIdMapFromProvenanceMarkers_WhenIdmapIsEmpty`, `.ImportAsync_PreservesExistingMapping_WhenSeedAttemptsToOverwrite`, `SqliteIdMapStoreTests.SeedWorkItemMappingsAsync_DoesNotOverwriteExistingEntry` -> B-MOD-128 |
| FR-009 | revision watermark skip | B | `RevisionLevelProgressTrackingTests.ImportAsync_SkipsRevisionsAtOrBelowWatermark_WhenWatermarkSet`, `.UpdateLastRevisionIndexAsync_IgnoresLowerValue_WhenWatermarkAlreadyHigher` -> B-MOD-129 |
| FR-010 | integrity check reports stale entries | B | `IdMapIntegrityCheckTests.CheckIntegrityAsync_ReturnsStaleEntries_WhenSomeMappedTargetsDoNotExist` -> B-MOD-130 |
| FR-015 | mapped target deleted -> record and move on | B | `PreventDuplicateWorkItemsTests.ProcessAsync_RecordsSkipAndAdvancesCursor_WhenMappedTargetWorkItemDeleted` -> B-MOD-131 (spec said "fail that revision": correct wording to code) |
| FR-017 | exclusive package lock | merge -> B-AGT-104 | |
| FR-008 | re-export delta then re-import | backlog | `RerunDeltaImportTests` covers import side only. |
| FR-013 | rebuild/integrity streaming | backlog | No memory-bound test. |
| FR-001, 006, 011, 012, 014, 016 | storage shape, strategies list, WAL | drop / merge (006 -> B-MOD-121, 012 -> B-MOD-111) | |

### 020-resumable-batching-cursor
| FR | statement | verdict | evidence / target |
|---|---|---|---|
| FR-001, 002 | resume from token when enabled; fresh without | B | `ResumableBatchingCursorDslTests.FetchAsync_WithSavedToken_YieldsOnlyItemsAfterSavedPosition`, `.FetchAsync_NoSavedToken_StartsFromBeginningWithoutError`, `WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_ResumeEnabled_NoToken_FallsBackToFreshStart` -> B-CNX-112 |
| FR-003, 004, 014 | fingerprint; mismatch rejected; non-throwing pre-check | B | `ResumableBatchingContractTests.Compute_ParameterOrder_DoesNotAffectFingerprint`, `.Compute_DifferentWhitespace_SameFingerprint`, `ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_FingerprintMismatch_ReturnsRejected`, `.EvaluateResumeDecisionAsync_PreCheck_ReturnsDecisionWithoutFetchingItems` -> B-CNX-113 |
| FR-006 | completion checkpoint emitted | B | `ResumableBatchingCursorDslTests.FetchAsync_WhenAllWindowsProcessed_EmitsCompletionCheckpoint` -> B-CNX-114 |
| FR-013 | inclusive ChangedDate boundary | B | `.FetchAsync_BoundaryClusterSameChangedDate_AllItemsProcessed` -> B-CNX-115 |
| FR-008 | duplicates passed through, caller dedups | B | `.FetchAsync_OverlappingWindows_YieldsDuplicateIdsWithoutSuppression` -> B-CNX-116 |
| FR-009, 010 | drift tolerated; beyond 20k without materialising | B | `.FetchAsync_ItemsReDateAfterInterruption_AllOriginalAndRedatedItemsProcessed`, `.FetchAsync_MoreThan20000Items_EnumeratesWithoutExceedingWiqlLimit` -> B-CNX-117 |
| FR-012 | resume decisions observable | backlog | |
| FR-015 | writer atomic-or-idempotent (caller contract) | backlog (seam doc) | |
| FR-005, 007, 011 | caller policy, ordering, unchanged default | drop | Covered by Constitution 4/5 or detail. |

## 3. Proposed entries

### docs/specs/agent/behaviours.md

### B-AGT-101: Package diagnostics log records
The agent writes each diagnostic log record at or above its configured level into the package as one NDJSON line with timestamp, level, category and message.
- Why: the package carries its own diagnostic history for offline support.
- Applies to: agent package logger provider
- Checked by: test:PackageDiagnosticsSinkTests.PackageLoggerProvider_WrittenRecords_ContainRequiredFields; test:PackageDiagnosticsSinkTests.PackageLoggerProvider_BelowMinimumLevel_RecordsAreDiscarded
- Source: specs/007-observability-logging FR-001..003
- See: B-AGT-103

### B-AGT-102: Package log failure never stops the run
When the package is unavailable for log writes, the logger does not throw and the migration continues.
- Why: logging must never cost a migration.
- Applies to: agent package logger provider
- Checked by: test:PackageDiagnosticsSinkTests.PackageLoggerProvider_PackageStoreUnavailable_DoesNotThrow
- Source: specs/007-observability-logging FR-005
- See: B-AGT-101

### B-AGT-103: Agent log level is independent of the control plane
The agent writes package diagnostics at its own configured level, whatever level the control plane accepts.
- Why: the package keeps full detail even when the control plane filters.
- Applies to: agent package logger provider
- Checked by: test:PackageDiagnosticsSinkTests.PackageLoggerProvider_AgentAtDebug_WritesDebugAndAboveRegardlessOfControlPlaneLevel
- Source: specs/007-observability-logging FR-028
- See: B-CP-103

### B-AGT-104: One writer per package
A second agent that tries to lock a package held by a live lock gets a lock-conflict error, and a stale lock is replaced.
- Why: two writers corrupt cursors and the ID map.
- Applies to: exclusive package lock
- Checked by: test:ExclusivePackageLockTests.AcquireLockAsync_WhenLiveLockExists_SecondAgentReceivesPackageLockConflictException; test:ExclusivePackageLockTests.AcquireLockAsync_WhenStaleLockExists_StaleLockReplacedAndNewAgentAcquires; test:ExclusivePackageLockTests.AcquireLockAsync_WhenDisposed_LockFileNoLongerExists
- Source: specs/009 FR-013; specs/019 FR-017
- See: CON-002

### docs/specs/agent/rules.md

### R-AGT-101: Log sinks never block the migration
Package log and progress sinks buffer through a bounded channel and drop the oldest records when full.
- Why: a slow store must never slow migration work.
- Applies to: package logger provider, package progress sink
- Checked by: review
- Source: specs/007-observability-logging FR-004, FR-007
- See: B-AGT-102

### docs/specs/control-plane/behaviours.md

### B-CP-101: Bounded per-job buffers
When a per-job diagnostics buffer reaches its cap, it keeps the records it has and discards further records.
- Why: a long job must not exhaust control plane memory.
- Applies to: diagnostic log store
- Checked by: test:DiagnosticLogStoreTests.Add_WhenSafetyCapReached_RetainsExistingAndDiscardsFurtherRecords
- Source: specs/002 FR-009; specs/007 FR-010
- See: CON-003

### B-CP-102: Followers end when the job ends
A subscriber to a job that has already ended is completed at once.
- Why: clients stop following finished jobs without polling.
- Applies to: diagnostic log store
- Checked by: test:DiagnosticLogStoreTests.Subscribe_WhenJobAlreadyCompleted_CompletesSubscriberImmediately
- Source: specs/002 FR-013
- See: B-CP-104

### B-CP-103: Diagnostics level filtering
The control plane discards records below its deployment minimum level and returns only records at or above a requested level.
- Why: operators choose noise level without losing the deployment floor.
- Applies to: diagnostic log store, `GET /jobs/{jobId}/diagnostics`
- Checked by: test:DiagnosticLogStoreTests.Add_WhenRecordIsBelowDeploymentMinimumLevel_DiscardsRecordBeforeBuffering; test:DiagnosticLogStoreTests.GetSnapshot_WhenLevelFilterIsProvided_ReturnsRecordsAtOrAboveRequestedLevel
- Source: specs/007 FR-010, FR-012, FR-029
- See: B-AGT-103

### B-CP-104: Live diagnostics follow
A live subscriber receives each new diagnostic record as it arrives, and a reconnecting subscriber gets recent records replayed.
- Why: operators watch jobs in real time.
- Applies to: diagnostic log store
- Checked by: test:DiagnosticLogStoreTests.Subscribe_WhenRecordIsAdded_NotifiesLiveSubscriberWithoutPollingSnapshot; test:DiagnosticLogStoreTests.DiagnosticsPanel_WhenReconnected_ReplaysRecentRecordsFromRingBuffer
- Source: specs/007 FR-011
- See: B-CP-102

### B-CP-105: Package log download
The control plane returns a job's progress or diagnostics run log from the package as NDJSON, and reports absence when the log does not exist.
- Why: operators fetch full logs without touching the package directly.
- Applies to: package log download
- Checked by: test:PackageLogDownloadDslTests.DownloadProgressLog_WhenFileExists_ReturnsContentsWithNdjsonContentType; test:PackageLogDownloadDslTests.DownloadDiagnosticsLog_WhenFileExists_ReturnsContentsWithNdjsonContentType; test:PackageLogDownloadDslTests.DownloadDiagnosticsLog_WhenFileAbsent_ReturnsNullIndicating404
- Source: specs/007 FR-016, FR-017
- See: CON-002

### B-CP-106: Job lifecycle states
A submitted job starts Queued and moves through Leased and Running to Completed or Failed.
- Why: every client reads one shared job state.
- Applies to: job store
- Checked by: test:JobStoreStateTests.Enqueue_SetsInitialStateToQueued; test:JobStoreStateTests.SetState_Leased_TransitionsFromQueued; test:JobStoreStateTests.SetState_Running_TransitionsFromLeased; test:JobStoreStateTests.SetState_Completed_TransitionsFromRunning; test:JobStoreStateTests.SetState_Failed_TransitionsFromRunning
- Source: specs/008-tui-job-dashboard FR-017
- See: CON-003

### B-CP-107: Metric snapshot round-trip
A metric snapshot serialises with camelCase names and keeps unset optional values as null.
- Why: clients tell "not measured" from zero.
- Applies to: MetricSnapshot
- Checked by: test:MetricSnapshotSerializationTests.RoundTrip_NullOptionalProperties_SerializesCorrectly; test:MetricSnapshotSerializationTests.Serialize_UsesCamelCasePropertyNames
- Source: specs/018 FR-032, FR-033
- See: B-PLT-106

### docs/specs/cli/behaviours.md

### B-CLI-101: Inventory fails clearly on bad credentials
`discovery inventory` with an invalid token exits non-zero with an error message.
- Why: operators see auth problems at once.
- Applies to: discovery inventory command
- Checked by: test:DiscoveryInventoryTests.DiscoveryInventory_InvalidPat_ExitsWithNonZeroCodeAndErrorMessage
- Source: specs/003 FR-002, FR-010
- See: B-CLI-102

### B-CLI-102: Inventory live table
`discovery inventory` shows a table at once and updates it per project with name, counts and last-updated time.
- Why: long inventories show progress.
- Applies to: discovery inventory command
- Checked by: test:DiscoveryInventoryTests.DiscoveryInventory_LiveTable_AppearsImmediatelyAndUpdatesPerProject; test:DiscoveryInventoryTests.DiscoveryInventory_Table_ShowsAllExpectedColumns; test:DiscoveryInventoryTests.DiscoveryInventory_UpdatedColumn_ReflectsLastCountUpdateTime
- Source: specs/003 FR-008
- See: B-MOD-101

### B-CLI-103: Inventory CSV summary
When inventory completes, it writes a summary CSV to the output directory, empty of rows when there are no projects.
- Why: results are kept for planning.
- Applies to: discovery inventory command
- Checked by: test:DiscoveryInventoryTests.DiscoveryInventory_Completion_CsvSavedToOutputDirectory; test:DiscoveryInventoryTests.DiscoveryInventory_ZeroProjects_CompletesCleanlyWithEmptyCsv
- Source: specs/003 FR-009
- See: B-CLI-102

### B-CLI-104: Progress and diagnostics commands
`manage progress` and `manage diagnostics` show a finished job's progress events and diagnostic records and exit zero.
- Why: operators read job history from the CLI.
- Applies to: manage progress, manage diagnostics
- Checked by: test:ManageProgressCommandTests.ManageProgressCommand_SystemTest_AfterExport_ExitsZero_AndShowsProgressEvents; test:ManageDiagnosticsCommandTests.ManageDiagnosticsCommand_SystemTest_AfterExport_ExitsZero_AndShowsDiagnosticOutput
- Source: specs/007 FR-015
- See: B-CP-104

### B-CLI-105: Export log level
`export --level` sets the job's diagnostic level, defaults to Information and rejects unknown values.
- Why: operators choose detail per job.
- Applies to: export command
- Checked by: test:ExportDefaultLogLevelTests.ExportCommand_DefaultLevel_WritesOnlyInformationAndAbove; test:ExportCommandFollowTests.ExportCommand_WithInvalidLevel_FailsValidation; test:ExportCommandFollowTests.ExportCommand_WithDebugLevel_WritesDiagnosticsNdjson
- Source: specs/007 FR-021, FR-022
- See: B-AGT-101

### B-CLI-106: Standalone export follows by default
In standalone mode, export streams diagnostics to the console and the local control plane accepts the operator's level.
- Why: a local run shows what it is doing.
- Applies to: export command, standalone host
- Checked by: test:ExportStandaloneImpliesFollowTests.StandaloneMode_ImpliesFollow_DiagnosticsStreamToConsole; test:DiagnosticLogStoreTests.StandaloneMode_OperatorLevelInformation_ControlPlaneAcceptsInformationAndAbove
- Source: specs/007 FR-024, FR-030
- See: B-CLI-107

### B-CLI-107: Remote export without follow returns at once
In remote mode without `--follow`, export prints the job ID and exits after submission.
- Why: scripts submit jobs without waiting.
- Applies to: export command
- Checked by: test:ExportRemoteNoFollowTests.ExportWithoutFollow_RemoteMode_PrintsJobIdAndExitsImmediately
- Source: specs/007 FR-025
- See: B-CLI-116

### B-CLI-108: Ctrl+C detaches, the job continues
Pressing Ctrl+C while following detaches the CLI and leaves the job running.
- Why: closing a view must never cancel a migration.
- Applies to: export command follow mode
- Checked by: test:ExportFollowDetachTests.Follow_CtrlC_DetachesWithoutCancellingJob
- Source: specs/007 FR-026
- See: CON-003

### B-CLI-109: TUI job list
The TUI shows visible jobs in a table and refreshes it within ten seconds of a change.
- Why: operators see all jobs at a glance.
- Applies to: TUI
- Checked by: test:TuiJobList_DslTests.TuiJobListView_WhenControlPlaneReachable_DisplaysTableWithJobColumns; test:TuiJobList_DslTests.TuiJobListView_WhenJobsChange_ListRefreshesWithinTenSeconds
- Source: specs/008-tui-job-dashboard FR-002, FR-003
- See: B-CLI-114

### B-CLI-110: TUI live progress
The TUI log view shows each pushed progress event for the selected job without operator action.
- Why: live progress needs no refresh.
- Applies to: TUI
- Checked by: test:TuiJobDetail_LiveDataStreaming_DslTests.TuiJobDetail_WhenProgressEventPushed_LogViewUpdatesWithoutOperatorAction
- Source: specs/008-tui-job-dashboard FR-005; specs/002 FR-018
- See: B-CLI-112

### B-CLI-111: TUI metrics polling
The TUI metrics panel refreshes from the telemetry endpoint of the selected job each poll interval.
- Why: metrics stay current alongside the event stream.
- Applies to: TUI
- Checked by: test:TuiJobDetail_LiveDataStreaming_DslTests.TuiJobDetail_WhenPollingIntervalElapses_MetricsPanelRefreshesFromTelemetryEndpointForSelectedJob; test:TuiMetricsPanelDslTests.TelemetryPoller_WhenIntervalElapses_PollsAgainAndUpdatesPanel
- Source: specs/008-tui-job-dashboard FR-006; specs/002 FR-020
- See: B-CLI-110

### B-CLI-112: TUI stream lifecycle
The TUI reconnects a dropped stream with exponential back-off and cancels every stream when the job is deselected.
- Why: views survive network blips and leak no subscriptions.
- Applies to: TUI
- Checked by: test:TuiJobDetail_LiveDataStreaming_DslTests.TuiJobDetail_WhenSseConnectionDrops_LogViewReconnectsWithExponentialBackOff; test:TuiJobDetail_LiveDataStreaming_DslTests.TuiJobDetail_WhenJobDeselected_AllSseSubscriptionsAreCancelledAndNoEventsDelivered
- Source: specs/008-tui-job-dashboard FR-008, FR-009; specs/002 FR-019
- See: B-CLI-110

### B-CLI-113: TUI diagnostics mode
Tab switches the TUI log view to diagnostics, which streams records with a level token per line.
- Why: operators see warnings next to progress.
- Applies to: TUI
- Checked by: test:TuiLogView_DiagnosticsToggle_DslTests.TuiLogView_WhenTabPressedInProgressMode_SwitchesToDiagnosticsModeAndStreamsDiagnostics; test:TuiLogView_DiagnosticsToggle_DslTests.TuiLogView_WhenDiagnosticWarningRecordPushed_LineAppearsWithLevelToken
- Source: specs/008-tui-job-dashboard FR-007; specs/007 FR-018..020
- See: B-CP-104

### B-CLI-114: TUI direct jump
`tui --job <id>` opens with that job selected and populated, and an unknown ID exits with a clear error.
- Why: operators go straight from a printed job ID to its view.
- Applies to: TUI
- Checked by: test:TuiDirectJump_DslTests.TuiDirectJump_WhenJobFlagProvided_JobRowIsPreSelectedAndPanelsPopulatedOnLaunch; test:TuiDirectJump_DslTests.TuiDirectJump_WhenJobIdIsUnknown_TuiExitsWithClearErrorMessage
- Source: specs/008-tui-job-dashboard FR-010, FR-016
- See: B-CLI-116

### B-CLI-115: TUI is a viewer
When the control plane is unreachable, the TUI exits with an actionable error naming the URL; with no URL it uses the default local URL.
- Why: the TUI never starts hosted services.
- Applies to: TUI
- Checked by: test:TuiJobList_DslTests.TuiCommand_WhenControlPlaneUnreachable_ExitsWithActionableErrorShowingUrl; test:TuiJobList_DslTests.TuiCommand_WhenNoUrlConfigured_ConnectsToDefaultLocalhostUrl
- Source: specs/008-tui-job-dashboard FR-011
- See: CON-002

### B-CLI-116: Job submission output
Job submission prints the job ID and the control plane URL on separate labelled lines, and a failure names the attempted URL.
- Why: operators can always find and follow a job.
- Applies to: export, import, migrate commands
- Checked by: test:PrintJobSubmittedTests.PrintJobSubmitted_WritesJobIdLine; test:PrintJobSubmittedTests.PrintJobSubmitted_WritesControlPlaneUrlLine; test:PrintJobSubmittedTests.PrintJobSubmitted_JobIdLineAppearsBeforeControlLine; test:PrintJobSubmittedTests.SubmissionFailure_ShowsAttemptedUrl_InErrorOutput
- Source: specs/008-tui-job-dashboard FR-012, FR-013
- See: B-CLI-114

### B-CLI-117: Dependency report location
`discovery dependencies` writes its CSV to the current directory, or to `--output` when given.
- Why: operators control where reports land.
- Applies to: discovery dependencies command
- Checked by: test:DiscoveryDependenciesTests.CliCommand_DiscoveryDependencies_WritesDefaultCsvToCurrentDirectory; test:DiscoveryDependenciesTests.CliCommand_DiscoveryDependencies_CustomOutputPath_WritesToSpecifiedPath
- Source: specs/012 FR-005, FR-009
- See: B-MOD-116

### B-CLI-118: Empty dependency report
With no external links, `discovery dependencies` still writes a header-only CSV.
- Why: an empty result is distinguishable from a failed run.
- Applies to: discovery dependencies command
- Checked by: test:DiscoveryDependenciesTests.CliCommand_DiscoveryDependencies_NoExternalLinks_WritesHeaderOnlyCsv
- Source: specs/012 FR-008
- See: B-CLI-117

### B-CLI-119: Cross-organisation links flagged
Cross-organisation links are reported with a warning and an action-required marker.
- Why: they need operator decisions before migration.
- Applies to: discovery dependencies command
- Checked by: test:DiscoveryDependenciesTests.CliCommand_DiscoveryDependencies_CrossOrgLinks_ShowsWarningAndActionRequired
- Source: specs/012 FR-004
- See: B-MOD-116

### docs/specs/connectors/behaviours.md

### B-CNX-101: Date-windowed WIQL under the result limit
Work item enumeration walks date windows backward and halves any window that hits the WIQL result limit before yielding it.
- Why: projects of any size enumerate without hitting the 20,000 cap.
- Applies to: WorkItemQueryWindowStrategy
- Checked by: test:WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_WindowsWalkBackward_EndEqualsStartOfPrevious; test:WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_WindowAtLimit_HalvesAndRetries_NoYieldForOversizeWindow; test:WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_MinWindowOverflows_FallsToLevel2_YieldsWindows
- Source: specs/003 FR-005, FR-006
- See: B-CNX-117

### B-CNX-102: Transient HTTP retry
HTTP and SDK calls retry on 429 and 5xx and throw once retries are used up; other errors are not retried.
- Why: transient service faults must not fail a migration.
- Applies to: connector retry policies
- Checked by: test:RetryPolicyTests.HttpRetryPolicy_RetriesThreeTimes_WhenConsecutive5xx; test:RetryPolicyTests.SdkRetryPolicy_Throws_AfterExhaustingRetries; test:RetryPolicyTests.SdkRetryPolicy_DoesNotRetry_OnUnrelatedExceptions
- Source: specs/006 FR-020
- See: B-MOD-107

### B-CNX-103: Simulated end-to-end
A job with a Simulated source and target exports, imports and migrates without any external system.
- Why: the full pipeline is testable offline.
- Applies to: Simulated connector
- Checked by: test:SimulatedMigrationCommandTests.Queue_Migrate_Sim_ProducesPackageWithRevisions; test:SimulatedMigrationCommandTests.Queue_Import_Sim_AcceptsWorkItems; test:SimulatedMigrationCommandTests.Queue_Export_Sim_ReSubmitWithoutForce_Resumes
- Source: specs/008-simulated-data-source FR-001, FR-002, FR-010
- See: CON-010

### B-CNX-104: Simulated source is deterministic and streaming
The Simulated source yields the same revisions for the same configuration, one at a time, and stops on cancellation.
- Why: repeatable runs make failures reproducible.
- Applies to: SimulatedWorkItemRevisionSource
- Checked by: test:SimulatedWorkItemRevisionSourceTests.GetRevisionsAsync_RevisionsAreDeterministic; test:SimulatedWorkItemRevisionSourceTests.GetRevisionsAsync_StreamsExpectedCount; test:SimulatedWorkItemRevisionSourceTests.GetRevisionsAsync_CancellationToken_StopsStream
- Source: specs/008-simulated-data-source FR-003; specs/017 FR-015
- See: CON-004

### B-CNX-105: Simulated inventory
Inventory against a Simulated source writes inventory artefacts for the generator's projects.
- Why: discovery is testable offline.
- Applies to: Simulated connector
- Checked by: test:SimulatedMigrationCommandTests.Queue_Inventory_Sim_WritesInventoryArtefacts; test:SimulatedProjectDiscoveryServiceTests.DiscoverProjectsAsync_GeneratorWithProjects_ReturnsProjectList
- Source: specs/008-simulated-data-source FR-006; specs/017 FR-021
- See: B-CNX-103

### B-CNX-106: Simulated target records without external writes
The Simulated target assigns sequential IDs, tracks what it receives and emits one progress event per work item.
- Why: import is checkable without a live target.
- Applies to: SimulatedWorkItemTarget
- Checked by: test:SimulatedWorkItemTargetTests.CreateWorkItemAsync_AssignsSequentialIds; test:SimulatedWorkItemTargetTests.WorkItemExistsAsync_ReturnsFalseBeforeCreate_ThenTrueAfterCreate; test:SimulatedImportTests.ImportAsync_EmitsOneProgressEvent_PerWorkItem
- Source: specs/008-simulated-data-source FR-008, FR-009
- See: B-CNX-103

### B-CNX-107: Scoped fetch streams and filters
The work item fetch service yields items batch by batch and drops items that fail the filter.
- Why: discovery stays memory-bounded.
- Applies to: IWorkItemFetchService (ADO, TFS)
- Checked by: test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_TwoWindows_StreamsItemsPerBatch; test:TfsWorkItemFetchServiceTests.TfsWorkItemFetchService_FilterExclusion_OnlyMatchingTypeYielded
- Source: specs/015 FR-003, FR-004
- See: CON-004

### B-CNX-108: Scoped fetch requests only declared fields
The fetch service requests and returns only the declared fields.
- Why: smaller payloads keep discovery fast.
- Applies to: IWorkItemFetchService (ADO, TFS)
- Checked by: test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_FieldProjection_PassedToGetWorkItemsAsync; test:TfsWorkItemFetchServiceTests.TfsWorkItemFetchService_FieldProjection_OnlyRequestedFieldsIncluded; test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_EmptyFields_ThrowsArgumentException
- Source: specs/015 FR-007
- See: B-CNX-107

### B-CNX-109: Scoped fetch never expands relations
The fetch service never asks for relation expansion.
- Why: relation expansion is the caller's choice.
- Applies to: AzureDevOpsWorkItemFetchService
- Checked by: test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_NeverPassesRelationsExpand_ToGetWorkItemsAsync
- Source: specs/015 FR-013
- See: B-CNX-108

### B-CNX-110: Scoped fetch honours cancellation
The fetch service passes the caller's cancellation token to every service call.
- Why: jobs stop promptly.
- Applies to: AzureDevOpsWorkItemFetchService
- Checked by: test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_CancellationToken_Propagated
- Source: specs/015 FR-014
- See: B-CNX-107

### B-CNX-111: Simulated resolution strategy
The Simulated connector returns the null resolution strategy when none is set and rejects an explicit one.
- Why: simulated targets have no provenance markers.
- Applies to: SimulatedResolutionStrategyFactory
- Checked by: test:SimulatedResolutionStrategyFactoryTests.CreateAsync_WhenStrategyIsEmpty_ReturnsNullResolutionStrategy; test:SimulatedResolutionStrategyFactoryTests.CreateAsync_WhenStrategyIsExplicit_ThrowsInvalidOperationException
- Source: specs/017 FR-019
- See: B-MOD-121

### B-CNX-112: Resumable batching start point
With resume on and a saved token, enumeration continues after the saved position; without a token it starts fresh.
- Why: large discoveries survive restarts.
- Applies to: WorkItemQueryWindowStrategy, fetch service
- Checked by: test:ResumableBatchingCursorDslTests.FetchAsync_WithSavedToken_YieldsOnlyItemsAfterSavedPosition; test:ResumableBatchingCursorDslTests.FetchAsync_NoSavedToken_StartsFromBeginningWithoutError; test:WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_ResumeEnabled_WithToken_SkipsUnboundedProbe
- Source: specs/020 FR-001, FR-002
- See: CON-005

### B-CNX-113: Resume is rejected when the query changes
A saved token carries a query fingerprint that ignores case, whitespace and parameter order, and a mismatch returns a rejected decision before any fetch.
- Why: resuming a different query would skip or repeat items.
- Applies to: resumable batching
- Checked by: test:ResumableBatchingContractTests.Compute_DifferentWhitespace_SameFingerprint; test:ResumableBatchingContractTests.Compute_ParameterOrder_DoesNotAffectFingerprint; test:ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_FingerprintMismatch_ReturnsRejected; test:ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_PreCheck_ReturnsDecisionWithoutFetchingItems
- Source: specs/020 FR-003, FR-004, FR-014
- See: B-CNX-112

### B-CNX-114: Completion checkpoint
When all windows are processed, the strategy emits a completion checkpoint.
- Why: a finished enumeration is not re-run.
- Applies to: resumable batching
- Checked by: test:ResumableBatchingCursorDslTests.FetchAsync_WhenAllWindowsProcessed_EmitsCompletionCheckpoint; test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_ResumeEnabled_EmitsCompletionCheckpoint
- Source: specs/020 FR-006
- See: B-CNX-112

### B-CNX-115: Inclusive resume boundary
Resuming includes items whose changed date equals the saved date.
- Why: items sharing a timestamp are never skipped.
- Applies to: resumable batching
- Checked by: test:ResumableBatchingCursorDslTests.FetchAsync_BoundaryClusterSameChangedDate_AllItemsProcessed
- Source: specs/020 FR-013
- See: B-CNX-116

### B-CNX-116: Duplicates pass through
The strategy yields duplicate IDs from overlapping windows and leaves deduplication to the caller.
- Why: the inclusive boundary trades duplicates for completeness.
- Applies to: resumable batching
- Checked by: test:ResumableBatchingCursorDslTests.FetchAsync_OverlappingWindows_YieldsDuplicateIdsWithoutSuppression
- Source: specs/020 FR-008
- See: B-CNX-115

### B-CNX-117: Enumeration tolerates drift and size
Items re-dated after an interruption are still processed, and more than 20,000 items enumerate without exceeding the WIQL limit.
- Why: real sources change and grow during long runs.
- Applies to: resumable batching
- Checked by: test:ResumableBatchingCursorDslTests.FetchAsync_ItemsReDateAfterInterruption_AllOriginalAndRedatedItemsProcessed; test:ResumableBatchingCursorDslTests.FetchAsync_MoreThan20000Items_EnumeratesWithoutExceedingWiqlLimit
- Source: specs/020 FR-009, FR-010
- See: B-CNX-101

### docs/specs/modules/behaviours.md

### B-MOD-101: Progressive inventory counts
Work item counting yields a cumulative count per window and ends with a complete snapshot.
- Why: operators see counts grow on large projects.
- Applies to: inventory service
- Checked by: test:InventoryServiceTests.CountWorkItemsAsync_StreamsCumulativeCountAndFinalCompleteSnapshot; test:InventoryServiceTests.RunCaptureAsync_StreamsProgressWithoutMaterialisingAllResults
- Source: specs/003 FR-007
- See: B-CLI-102

### B-MOD-102: Canonical revision folder
Export writes each revision's full content to `WorkItems/yyyy-MM-dd/<ticks>-<workItemId>-<revisionIndex>/revision.json`.
- Why: lexical folder order is replay order.
- Applies to: WorkItemExportOrchestrator
- Checked by: test:WorkItemExportOrchestratorTests.BuildFolderPath_ProducesCanonicalFormat; test:WorkItemExportOrchestratorTests.ExportAsync_SerialisesFull_WorkItemRevision_NotJustMetadata
- Source: specs/006 FR-003
- See: B-MOD-117

### B-MOD-103: Cursor follows attachments
Export advances the cursor for a revision only after its attachments are written.
- Why: a crash never leaves a revision marked done without its files.
- Applies to: WorkItemExportOrchestrator
- Checked by: test:WorkItemExportOrchestratorTests.ExportAsync_CursorWrittenAfterAttachments; test:WorkItemExportOrchestratorTests.ExportAsync_WritesOneCursorPerRevision
- Source: specs/006 FR-004, FR-005
- See: CON-005

### B-MOD-104: Delta attachments
Export downloads an attachment only when its URL is new compared with the previous revision.
- Why: unchanged binaries are not stored twice.
- Applies to: WorkItemExportOrchestrator
- Checked by: test:WorkItemExportOrchestratorTests.ExportAsync_DeltaDetection_SkipsSameUrlOnAdjacentRevisions; test:WorkItemExportOrchestratorTests.ExportAsync_DeltaDetection_DownloadsDifferentUrls
- Source: specs/006 FR-004a
- See: B-MOD-103

### B-MOD-105: Export resumes from its cursor
A resumed export skips revisions already written, including when the source delivers items out of order.
- Why: re-running export is safe and cheap.
- Applies to: WorkItemExportOrchestrator
- Checked by: test:WorkItemExportOrchestratorTests.ExportAsync_WhenCursorSet_SkipsAlreadyExportedRevisions; test:WorkItemExportOrchestratorTests.ExportAsync_WhenCursorSet_OutOfOrderDelivery_DoesNotSkipUnexportedOlderItems; test:WorkItemExportOrchestratorTests.FastForward_WritesOnlyNewRevisionsWhenPartiallyExported
- Source: specs/006 FR-006; specs/009 FR-001, FR-002
- See: CON-005

### B-MOD-106: Export progress per work item
Export emits a progress event for each work item it completes.
- Why: operators follow export progress.
- Applies to: WorkItemExportOrchestrator
- Checked by: test:WorkItemExportOrchestratorTests.ExportAsync_EmitsProgressPerWorkItem
- Source: specs/006 FR-007
- See: B-CLI-110

### B-MOD-107: Failed attachments do not stop export
When an attachment cannot be fetched, export counts it as failed and carries on.
- Why: one bad binary must not block a migration.
- Applies to: WorkItemExportOrchestrator
- Checked by: test:WorkItemExportOrchestratorTests.ExportAsync_AttachmentFailure_IncrementsFailedCounter
- Source: specs/006 FR-020a
- See: B-CNX-102

### B-MOD-108: Import skips completed folders
A resumed import skips every revision folder at or before the cursor.
- Why: re-running import is safe.
- Applies to: import resume
- Checked by: test:ImportResumeDecisionResolverTests.Resolve_FolderBeforeLastProcessed_Skips; test:ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageCompleted_Skips; test:RerunDeltaImportTests.ImportAsync_SkipsCompletedFolders_WhenResumingFromCursor
- Source: specs/009 FR-003
- See: CON-005

### B-MOD-109: Import resumes at the next stage
A partly processed folder resumes at the stage after the last one recorded.
- Why: no stage runs twice on the target.
- Applies to: import resume, revision stage pipeline
- Checked by: test:ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageCreatedOrUpdated_ResumesAtAppliedFields; test:ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageAppliedFields_ResumesAtAppliedLinks; test:WorkItemRevisionStagePipelineTests.ShouldRunStage_ResumeAtAppliedLinks_SkipsCreatedOrUpdatedAndAppliedFields
- Source: specs/009 FR-004
- See: B-MOD-117

### B-MOD-110: No duplicate target work items
Import creates a target work item and records its mapping only when no valid mapping exists; otherwise it reuses the mapped item.
- Why: re-runs never duplicate work items.
- Applies to: revision folder processor
- Checked by: test:PreventDuplicateWorkItemsTests.ProcessAsync_CreatesNewWorkItemAndRecordsMapping_WhenNoMappingExists; test:PreventDuplicateWorkItemsTests.ProcessAsync_SkipsCreation_WhenValidMappingExists
- Source: specs/009 FR-005; specs/013 FR-015; specs/019 FR-002, FR-003
- See: B-PKG-103

### B-MOD-111: Attachments upload once
Import uploads an attachment only when it has no recorded mapping and records the mapping after upload.
- Why: re-runs never duplicate attachments.
- Applies to: attachment replay
- Checked by: test:AttachmentReplayServiceTests.ReplayAsync_UploadsUnmappedAttachment_AndPersistsMapping; test:StreamingImportReplayTests.ImportAsync_UploadsAttachment_WhenRevisionFolderContainsAttachmentFile; test:SqliteIdMapStoreTests.SetAttachmentMappingAsync_ThenGet_ReturnsAttachmentId
- Source: specs/009 FR-006; specs/013 FR-008; specs/019 FR-012
- See: B-MOD-110

### B-MOD-112: Forced fresh import keeps the ID map
A forced fresh import deletes the cursor and keeps the ID map.
- Why: a restart re-plays without duplicating target items.
- Applies to: import
- Checked by: test:RerunDeltaImportTests.ImportAsync_DeletesCursorButPreservesIdMap_WhenForceFreshMode
- Source: specs/009 FR-007
- See: B-MOD-110

### B-MOD-113: Embedded images are captured
Export downloads images that HTML and Markdown fields point at in the source organisation and rewrites each reference to the local file.
- Why: images survive loss of the source.
- Applies to: embedded image export
- Checked by: test:EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_WhenAdoImageUrl_DownloadsAndRewritesSrc; test:EmbeddedImageExportServiceTests.ExportImagesFromMarkdownAsync_WhenMarkdownImageUrl_RewritesToLocalFilename
- Source: specs/010 FR-005, FR-006, FR-009, FR-010
- See: B-MOD-119

### B-MOD-114: Unreachable images keep their URL
When an image cannot be downloaded, export keeps the original URL and continues.
- Why: content is never lost to a failed fetch.
- Applies to: embedded image export
- Checked by: test:EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_When404_PreservesUrlAndContinues; test:EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_WhenDownloaderReturnsNull_PreservesOriginalUrl
- Source: specs/010 FR-012
- See: B-MOD-113

### B-MOD-115: One download per image per document
An image URL repeated within one document is downloaded once.
- Why: no duplicate binaries.
- Applies to: embedded image export
- Checked by: test:EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_WhenSameUrlTwice_DownloadsOnce
- Source: specs/010 FR-013
- See: B-MOD-113

### B-MOD-116: Project dependency outputs
Dependency analysis writes a consolidated dependency CSV and a Mermaid flowchart that marks cross-organisation targets as external.
- Why: operators plan migration order from project dependencies.
- Applies to: dependency analyser
- Checked by: test:DependencyAnalyserTests.AnalyseAsync_WritesAnalysisDependenciesCsvAndMmd; test:TransitiveMermaidBuilderTests.Build_OutputStartsWithFlowchartLR; test:TransitiveMermaidBuilderTests.Build_CrossOrgTarget_GetsExternalClass
- Source: specs/012 FR-015, FR-017
- See: B-CLI-117

### B-MOD-117: Ordered, streamed import replay
Import replays revision folders one at a time in lexical order through five stages (CreatedOrUpdated, AppliedFields, AppliedLinks, UploadedAttachments, AppliedComments) and calls only the target.
- Why: target history matches source order.
- Applies to: WorkItems import
- Checked by: test:StreamingImportReplayTests.ImportAsync_ProcessesEachRevision_InLexicographicFolderOrder; test:StreamingImportReplayTests.ImportAsync_CallsOnlyTargetApi_NeverSourceApi; test:StreamingImportReplayTests.ImportAsync_AppliesTitleStateAndAssignedTo_FromRevisionJson; test:WorkItemRevisionStagePipelineTests.StageNames_ContainsFiveStagesInExecutionOrder
- Source: specs/013 FR-002..004, FR-006
- See: CON-001

### B-MOD-118: Comments are replayed
Import creates target comments from comment folders and inline comments, and skips deleted comments.
- Why: discussion history moves with the work item.
- Applies to: WorkItems import comments
- Checked by: test:ImportCommentsTests.ImportAsync_CreatesComment_WhenCommentFolderPresentAndExtensionEnabled; test:ImportCommentsTests.ImportAsync_CreatesInlineComment_WhenRevisionFolderContainsNonDeletedComment; test:ImportCommentsTests.ImportAsync_DoesNotCreateComment_WhenCommentIsDeleted
- Source: specs/013 FR-011, FR-012; specs/010 FR-015
- See: B-MOD-120

### B-MOD-119: Embedded images are re-hosted
Import uploads embedded images to the target and rewrites their references before applying fields.
- Why: images render on the target.
- Applies to: WorkItems import images
- Checked by: test:ImportEmbeddedImagesTests.ProcessAsync_UploadsImageAndRewritesUrl_WhenEmbeddedImagesExtensionEnabled
- Source: specs/013 FR-013
- See: B-MOD-113

### B-MOD-120: Import honours extension switches
A disabled comments or embedded-images extension makes import skip that work and keep the original content.
- Why: operators choose what moves.
- Applies to: WorkItems import
- Checked by: test:ImportCommentsTests.ImportAsync_SkipsCommentFolders_WhenCommentsExtensionDisabled; test:ImportEmbeddedImagesTests.ProcessAsync_SkipsUploadAndPreservesOriginalUrl_WhenEmbeddedImagesExtensionDisabled; test:WorkItemsModuleImportTests.ImportAsync_WhenReplayLeversDisableAttachmentsAndImages_PassesDisabledExtensionsToProcessor
- Source: specs/013 FR-016
- See: B-MOD-118

### B-MOD-121: Target-side resolution strategies
With a TargetField or TargetHyperlink strategy, import seeds mappings from the target and skips creating items already there.
- Why: a migrated target is recognised without the package's map.
- Applies to: work item resolution strategies
- Checked by: test:WorkItemResolutionStrategiesTests.ImportAsync_CallsSeedAsync_AndSkipsCreation_WhenTargetFieldStrategySeededMapping; test:WorkItemResolutionStrategiesTests.ImportAsync_CallsSeedAsync_AndSkipsCreation_WhenTargetHyperlinkStrategySeededMapping
- Source: specs/013 FR-020..023; specs/019 FR-006
- See: B-MOD-128

### B-MOD-122: Field filter semantics
Field filters combine with AND; an include filter rejects an item missing the field and an exclude filter passes it.
- Why: scoping is predictable.
- Applies to: WorkItemFieldFilterEvaluator
- Checked by: test:WorkItemFieldFilterEvaluatorTests.PassesFilters_AndSemantics_OneFailsReturnsFalse; test:WorkItemFieldFilterEvaluatorTests.PassesFilters_Regex_MissingField_ReturnsFalse; test:WorkItemFieldFilterEvaluatorTests.PassesFilters_NotRegex_MissingField_ReturnsTrue; test:WorkItemFieldFilterEvaluatorTests.PassesFilters_IncludeAndExclude_ExcludeHits_ReturnsFalse
- Source: specs/014 FR-001, FR-003, FR-004
- See: B-MOD-124

### B-MOD-123: WIQL scope with default fallback
An organisation's WIQL scope is the base query for discovery, and a missing or empty one falls back to the platform default.
- Why: operators narrow discovery per organisation.
- Applies to: inventory service
- Checked by: test:InventoryServiceScopeTests.InventoryService_WiqlScope_UsesCustomQueryForDiscovery; test:InventoryServiceScopeTests.InventoryService_NoWiqlScope_UsesPlatformDefaultQuery; test:InventoryServiceScopeTests.InventoryService_EmptyWiqlQuery_FallsBackToPlatformDefault
- Source: specs/014 FR-007, FR-008
- See: B-MOD-124

### B-MOD-124: Filters apply to inventory and export
Inventory counts and export writes only work items that pass the configured filters.
- Why: every phase sees the same scope.
- Applies to: inventory service, WorkItemExportOrchestrator
- Checked by: test:InventoryServiceScopeTests.InventoryService_FilterScope_CountsOnlyMatchingWorkItems; test:InventoryServiceScopeTests.InventoryService_CombinedWiqlAndFilterScope_AppliesBothConstraints; test:WorkItemExportOrchestratorTests.ExportAsync_WithFilterAndMatchingItems_OnlyExportsMatchingWorkItems
- Source: specs/014 FR-009, FR-010
- See: B-MOD-125

### B-MOD-125: Import filters on the last revision
During import, a work item passes or fails the filter on its last revision in the package.
- Why: one decision per work item, never per revision.
- Applies to: WorkItems import
- Checked by: test:FilterScopeImportTests.ImportAsync_EvaluatesLastRevisionOnly_WhenFilteringWorkItems; test:WorkItemOrchestratorFilterTests.ImportAsync_FilterEvaluatesLastRevisionOnly
- Source: specs/014 FR-012
- See: B-MOD-124

### B-MOD-126: Empty filter result completes
A run whose filters match no work items completes successfully.
- Why: an empty scope is not a failure.
- Applies to: WorkItems import
- Checked by: test:FilterScopeImportTests.ImportAsync_CompletesSuccessfully_WhenZeroWorkItemsPassFilter
- Source: specs/014 FR-013
- See: B-MOD-125

### B-MOD-127: Provenance written after create
After creating a target work item, import writes a provenance marker naming the source item.
- Why: the map can be rebuilt from the target.
- Applies to: WorkItems import
- Checked by: test:WorkItemResolutionStrategiesTests.ImportAsync_WritesProvenance_AfterNewWorkItemCreated
- Source: specs/019 FR-004
- See: B-MOD-128

### B-MOD-128: ID map rebuild never overwrites
When the ID map is empty, import seeds it from target provenance markers and never overwrites an existing mapping.
- Why: a lost map recovers without corrupting good entries.
- Applies to: ID map, resolution strategies
- Checked by: test:RebuildIdMapFromTargetTests.ImportAsync_SeedsIdMapFromProvenanceMarkers_WhenIdmapIsEmpty; test:RebuildIdMapFromTargetTests.ImportAsync_PreservesExistingMapping_WhenSeedAttemptsToOverwrite; test:SqliteIdMapStoreTests.SeedWorkItemMappingsAsync_DoesNotOverwriteExistingEntry
- Source: specs/019 FR-005, FR-007
- See: B-MOD-127

### B-MOD-129: Revision watermark
Import skips revisions at or below a work item's recorded watermark, and the watermark only moves up.
- Why: delta re-imports apply only new revisions.
- Applies to: ID map, WorkItems import
- Checked by: test:RevisionLevelProgressTrackingTests.ImportAsync_SkipsRevisionsAtOrBelowWatermark_WhenWatermarkSet; test:RevisionLevelProgressTrackingTests.UpdateLastRevisionIndexAsync_IgnoresLowerValue_WhenWatermarkAlreadyHigher; test:RerunDeltaImportTests.ImportAsync_SkipsAlreadyAppliedRevisions_ViaWatermark
- Source: specs/019 FR-009
- See: B-MOD-108

### B-MOD-130: ID map integrity check
The integrity check returns the mappings whose target work items no longer exist.
- Why: operators find stale mappings before import.
- Applies to: ID map
- Checked by: test:IdMapIntegrityCheckTests.CheckIntegrityAsync_ReturnsStaleEntries_WhenSomeMappedTargetsDoNotExist; test:IdMapIntegrityCheckTests.CheckIntegrityAsync_ReturnsEmpty_WhenAllMappedTargetsExist
- Source: specs/019 FR-010
- See: B-MOD-131

### B-MOD-131: Deleted mapped target is skipped and recorded
When a mapped target work item has been deleted, import records a skip for that revision and advances the cursor.
- Why: one deleted item must not stop the run.
- Applies to: revision folder processor
- Checked by: test:PreventDuplicateWorkItemsTests.ProcessAsync_RecordsSkipAndAdvancesCursor_WhenMappedTargetWorkItemDeleted
- Source: specs/019 FR-015 (corrected: the spec said the revision fails)
- See: B-MOD-130

### docs/specs/modules/rules.md

### R-MOD-101: Modules pass endpoint options through untouched
Modules hand the job's source and target options to connector factories as given.
- Why: connector details stay in connector assemblies.
- Applies to: all modules
- Forbidden: a module reading a connector-specific field (URL, project, credentials) from job endpoints.
- Checked by: review
- Source: specs/017 FR-003, FR-006, FR-010..013
- See: CON-006

### docs/specs/package/behaviours.md

### B-PKG-101: Progress run log
Each progress event appended to the package lands as one line in the progress run log, and diagnostics in the diagnostics run log.
- Why: the package keeps its own progress history.
- Applies to: package log append
- Checked by: test:PackageLogAppendTests.AppendLogAsync_ProgressStream_AppendsToProgressRunLog; test:PackageLogAppendTests.AppendLogAsync_DiagnosticsStream_AppendsToDiagnosticsRunLog
- Source: specs/007 FR-006
- See: B-AGT-101

### B-PKG-102: Independent module cursors
Each module keeps its own cursor, and a cursor points at the last folder that completed.
- Why: one module's progress never moves another's.
- Applies to: checkpointing
- Checked by: test:CursorResumeDslTests.WriteCursorAsync_MultipleModules_MaintainIndependentCursors; test:CursorResumeDslTests.ReadCursorAsync_AfterCrash_CursorStillPointsToLastSuccessfulFolder
- Source: specs/009 FR-009
- See: CON-005

### B-PKG-103: SQLite ID map
The package's ID map stores source-to-target work item and attachment mappings and returns null for unmapped IDs.
- Why: identity survives restarts inside the package.
- Applies to: SqliteIdMapStore
- Checked by: test:SqliteIdMapStoreTests.InitializeAsync_CreatesTablesIfNotExists; test:SqliteIdMapStoreTests.SetWorkItemMappingAsync_ThenGet_ReturnsTargetId; test:SqliteIdMapStoreTests.GetTargetWorkItemIdAsync_WhenNotMapped_ReturnsNull
- Source: specs/013 FR-005, FR-019; specs/019 FR-001
- See: B-MOD-110

### docs/specs/platform/behaviours.md

### B-PLT-101: Well-known activity sources
Activity sources are declared as constants and carry job ID and module tags.
- Why: traces correlate across processes.
- Applies to: telemetry
- Checked by: test:ActivitySourceRegistrationTests.AllWellKnownSources_AreDeclaredAsConstants; test:ActivitySourceRegistrationTests.ActivityTags_CanCarryJobIdAndModule
- Source: specs/002 FR-001, FR-004
- See: R-PLT-101

### B-PLT-102: Token references
A token written as `env:NAME` resolves from that environment variable and fails if it is unset; any other value is used as given.
- Why: secrets stay out of config files.
- Applies to: TokenResolver
- Checked by: test:TokenResolverTests.Resolve_EnvVarPrefix_ReturnsEnvVarValue; test:TokenResolverTests.Resolve_EnvVarPrefix_UnsetVariable_Throws; test:TokenResolverTests.Resolve_LiteralToken_ReturnsSameValue
- Source: specs/003 FR-015
- See: B-PLT-103

### B-PLT-103: System tests use live credentials from the environment
System tests read the organisation and token from the environment, fail with a clear message when either is missing, and never echo the token.
- Why: live checks run the same locally and in CI without leaking secrets.
- Applies to: system test harness
- Checked by: test:SystemTestLocalExecutionTests.ValidEnvConfiguration_ConnectivitySucceeds; test:SystemTestLocalExecutionTests.MissingEnvVars_FailIfNotConfigured_ThrowsWithClearMessage; test:SystemTestCiExecutionTests.CiExecution_LiveExecution_PatNotInConnectivityOutput
- Source: specs/005 FR-001..004, FR-010 (corrected: fails, never skips)
- See: B-PLT-104

### B-PLT-104: System tests clean up
System tests leave no artefacts after disposal, also when execution throws after setup.
- Why: live environments stay clean.
- Applies to: system test harness
- Checked by: test:SystemTestLocalExecutionTests.ArtifactCleanup_NoArtifactsPersistAfterDisposal; test:SystemTestContextTests.CleanupIsAttempted_WhenExecutionThrowsAfterSetup
- Source: specs/005 FR-012
- See: B-PLT-103

### B-PLT-105: Polymorphic endpoint options
Endpoint options deserialise to the connector type registered for their `type`, and an unknown type fails naming the value.
- Why: new connectors plug in without changing shared code.
- Applies to: EndpointOptionsTypeRegistry, polymorphic converter
- Checked by: test:PolymorphicEndpointOptionsConverterTests.Deserialize_AzureDevOpsServices_ReturnsAzureDevOpsEndpointOptions; test:PolymorphicEndpointOptionsConverterTests.Deserialize_UnknownType_ExceptionMessageContainsDiscriminatorValue; test:EndpointOptionsTypeRegistryTests.Register_DuplicateKeyWithDifferentType_ThrowsInvalidOperationException; test:EndpointOptionsTypeRegistryTests.TryGetType_IsCaseInsensitive
- Source: specs/017 FR-004, FR-005
- See: R-MOD-101

### B-PLT-106: Work item processing metrics
Processing a work item records attempted, completed, failed and retried counters, a duration histogram, size histograms and an in-flight count.
- Why: operators see throughput and failure rates.
- Applies to: migration metrics
- Checked by: test:PlatformMetricsTests.RecordWorkItemAttempted_EmitsCorrectInstrumentAndTags; test:ExportMetricsTests.Export_EmitsAttemptedCounter_WithExactCount; test:ExportMetricsTests.Export_EmitsRetriedCounter_OncePerRetry; test:ExportMetricsTests.Export_EmitsDurationHistogram; test:PlatformMetricsTests.InFlightCounter_NetValue_DecreasesMonotonicallyAsItemsComplete
- Source: specs/018 FR-007..016, FR-030
- See: R-PLT-101

### B-PLT-107: Post-flight correctness metrics
Post-flight validation counts missing revisions and broken links on sampled items and emits nothing at sample rate zero.
- Why: correctness is measured, not assumed.
- Applies to: post-flight validation
- Checked by: test:PostFlightCorrectnessMetricsTests.PostFlightValidation_MatchingRevisionCounts_ProducesZeroMissingAndZeroDelta; test:PostFlightCorrectnessMetricsTests.PostFlightValidation_FewerTargetRevisions_IncrementsRevisionsMissingCounter; test:PostFlightCorrectnessMetricsTests.PostFlightValidation_BrokenLinks_AreDetectedAndCounted; test:PostFlightCorrectnessMetricsTests.PostFlightValidation_SampleRateZero_EmitsNoCorrectnessMetrics
- Source: specs/018 FR-020..024
- See: B-PLT-106

### B-PLT-108: Idempotency counters exist from start-up
The duplicate, changed-on-rerun and resume counters are registered at start-up.
- Why: dashboards show zero rather than missing series.
- Applies to: migration metrics
- Checked by: test:PlatformMetricsTests.IdempotencyCounters_AreRegisteredAtStartup
- Source: specs/018 FR-025..029
- See: B-PLT-106

### docs/specs/platform/rules.md

### R-PLT-101: Metric names
Every metric name starts with the platform prefix, uses dots for hierarchy and is unique.
- Why: one naming scheme keeps dashboards queryable.
- Applies to: WellKnownMetricNames
- Forbidden: underscores as hierarchy separators.
- Checked by: test:WellKnownMetricNamesTests.AllConstants_StartWithPlatformPrefix; test:WellKnownMetricNamesTests.AllConstants_UseDotSeparatedHierarchy; test:WellKnownMetricNamesTests.AllConstants_DoNotUseUnderscoresAsHierarchySeparators; test:WellKnownMetricNamesTests.AllConstants_AreUnique
- Source: specs/018 FR-001..003
- See: B-PLT-106

(R-CNX-101 from specs/015 FR-008 is a merge into CON-010, no new text.)

## 4. Backlog items (true or wanted, no proving test)

1. specs/003 FR-013/014: absent `projects` enumerates all projects of the organisation.
2. specs/006 FR-018/019: attachment streamed without buffering; SHA-256 recorded.
3. specs/007 FR-017: log download from blob-hosted packages.
4. specs/007 FR-027: follow prints a summary at terminal state.
5. specs/008-sim FR-011: auto-chosen seed logged and recorded in package.
6. specs/008-sim FR-012: work item type distribution configurable.
7. specs/008-tui FR-014: TUI forwards CLI credential.
8. specs/008-tui FR-015: terminal marker and no reconnect after job end.
9. specs/009 FR-008: Both mode tracks export/import phases independently.
10. specs/009 FR-011: resume detection emits an event with module, cursor, skipped count.
11. specs/009 FR-012: resume never overwrites earlier package files.
12. specs/010 FR-001..004, 016: comment export per folder with cursor; every comment version kept.
13. specs/010 FR-007/008: images inside comment text.
14. specs/010 FR-011: foreign-organisation images kept with warning.
15. specs/010 FR-015 (export): deleted comments excluded unless configured.
16. specs/012 FR-010/011/012/016: inaccessible targets recorded, `--wiql`, max concurrency, GroupId.
17. specs/013 FR-007: existing links skipped on re-run.
18. specs/013 FR-014: progress per revision folder on the ADO path.
19. specs/014 FR-005/005a: invalid regex fails at start-up; 2 s regex timeout.
20. specs/014 FR-011: skipped item diagnostic detail by level.
21. specs/017 FR-022/023/025: deterministic simulated counts, attachment bytes, comments.
22. specs/018 FR-004/006: mandatory tags; no high-cardinality tags.
23. specs/019 FR-008/013: re-export delta end to end; streaming rebuild/integrity check.
24. specs/020 FR-012/015: resume decisions observable; checkpoint writer contract.

## 5. Merge clusters and open questions

Merge clusters:
- Export resume: specs/006 FR-006 + specs/009 FR-001/002 -> B-MOD-105.
- Duplicate prevention: specs/009 FR-005 + specs/013 FR-015 + specs/019 FR-002/003 -> B-MOD-110.
- Attachment mapping: specs/009 FR-006 + specs/013 FR-008 + specs/019 FR-012 -> B-MOD-111.
- Package lock: specs/009 FR-013 + specs/019 FR-017 -> B-AGT-104.
- TUI streaming: specs/002 FR-018..020 + specs/007 FR-018..020 + specs/008-tui -> B-CLI-110..113.
- Resolution strategies: specs/013 FR-020..023 + specs/019 FR-006 -> B-MOD-121.
- No-stub connectors: specs/015 FR-008 -> CON-010.

Open questions for Martin:
1. Q1: Are these B- entries wanted in `docs/specs/<system>/behaviours.md`, or as B- entries inside each `rules.md`? (Brief does not fix the file name; I used `behaviours.md`.)
2. Q2: Retention of resolved/archived specs/001-020 folders: delete, or move under an archive path?
3. Q3: `MigrateLogsDslTests` still tests a `logs` command (snapshot/follow) that specs/007 FR-015 replaced with `manage progress`/`manage diagnostics`. Is the `logs` command still live, or is that test dead weight?
4. Q4: specs/005 FR-004 (skip with Inconclusive) is dropped as a guardrail breach; confirm.
5. Q5: Retry count: specs/006 says 8 retries, tests prove 3 (`RetryPolicyTests.HttpRetryPolicy_RetriesThreeTimes_WhenConsecutive5xx`). I worded B-CNX-102 without a number. OK?
6. Q6: R-AGT-101 (bounded channel, drop-oldest) has no test; keep as a rule checked by review, or make it a backlog item for a test?
7. Q7: R-MOD-101 could be checked by `AdoBoundaryIsolationTests` / `ModuleIsolationTests`; I did not verify their individual methods prove it. Want me to check?
8. Q8: "No high-cardinality metric tags" (specs/018 FR-006) is a good rule but unproven; add as R-PLT-102 checked by review?
