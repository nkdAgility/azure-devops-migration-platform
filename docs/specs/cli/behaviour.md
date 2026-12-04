---
kind: behaviour
system: cli
prefix: CLI
---

# CLI behaviour

### B-CLI-001: Inventory fails clearly on bad credentials

`discovery inventory` with an invalid token exits non-zero with an error message.

- **Proven by:** `test:DiscoveryInventoryTests.DiscoveryInventory_InvalidPat_ExitsWithNonZeroCodeAndErrorMessage`
- **Rules:** R-CLI-009

### B-CLI-002: Inventory shows a live table

`discovery inventory` shows a table at once and updates it per project with name, counts and last-updated time.

- **Proven by:** `test:DiscoveryInventoryTests.DiscoveryInventory_LiveTable_AppearsImmediatelyAndUpdatesPerProject`, `test:DiscoveryInventoryTests.DiscoveryInventory_Table_ShowsAllExpectedColumns`, `test:DiscoveryInventoryTests.DiscoveryInventory_UpdatedColumn_ReflectsLastCountUpdateTime`

### B-CLI-003: Inventory writes a CSV summary

When inventory completes it writes a summary CSV to the output directory, with no rows when there are no projects.

- **Proven by:** `test:DiscoveryInventoryTests.DiscoveryInventory_Completion_CsvSavedToOutputDirectory`, `test:DiscoveryInventoryTests.DiscoveryInventory_ZeroProjects_CompletesCleanlyWithEmptyCsv`

### B-CLI-004: Progress and diagnostics commands read a finished job

`manage progress` and `manage diagnostics` show a finished job's progress events and diagnostic records and exit zero.

- **Proven by:** `test:ManageProgressCommandTests.ManageProgressCommand_SystemTest_AfterExport_ExitsZero_AndShowsProgressEvents`, `test:ManageDiagnosticsCommandTests.ManageDiagnosticsCommand_SystemTest_AfterExport_ExitsZero_AndShowsDiagnosticOutput`
- **Seams:** S-CP-002

### B-CLI-005: Queue sets the job's diagnostic level

`queue --level` sets the job's diagnostic level, defaults to Information and rejects unknown values.

- **Proven by:** `test:ExportDefaultLogLevelTests.ExportCommand_DefaultLevel_WritesOnlyInformationAndAbove`, `test:ExportCommandFollowTests.ExportCommand_WithInvalidLevel_FailsValidation`, `test:ExportCommandFollowTests.ExportCommand_WithDebugLevel_WritesDiagnosticsNdjson`

### B-CLI-006: Standalone mode follows by default

Without `--url`, `queue` follows the job, streams diagnostics to the console, and the local control plane accepts records at the operator's level and above.

- **Proven by:** `test:ExportStandaloneImpliesFollowTests.StandaloneMode_ImpliesFollow_DiagnosticsStreamToConsole`, `test:DiagnosticLogStoreTests.StandaloneMode_OperatorLevelInformation_ControlPlaneAcceptsInformationAndAbove`
- **Seams:** S-CP-002

### B-CLI-007: Remote submission without follow returns at once

With `--url` and no `--follow`, `queue` prints the job ID and exits after submission.

- **Proven by:** `test:ExportRemoteNoFollowTests.ExportWithoutFollow_RemoteMode_PrintsJobIdAndExitsImmediately`
- **Seams:** S-CP-004

### B-CLI-008: Ctrl+C detaches and the job continues

Pressing Ctrl+C while following detaches the CLI and leaves the job running.

- **Proven by:** `test:ExportFollowDetachTests.Follow_CtrlC_DetachesWithoutCancellingJob`
- **Rules:** R-CLI-004

### B-CLI-009: TUI job list refreshes

The TUI shows visible jobs in a table and refreshes it within ten seconds of a change.

- **Proven by:** `test:TuiJobList_DslTests.TuiJobListView_WhenControlPlaneReachable_DisplaysTableWithJobColumns`, `test:TuiJobList_DslTests.TuiJobListView_WhenJobsChange_ListRefreshesWithinTenSeconds`

### B-CLI-010: TUI shows live progress

The TUI log view shows each pushed progress event for the selected job without operator action.

- **Proven by:** `test:TuiJobDetail_LiveDataStreaming_DslTests.TuiJobDetail_WhenProgressEventPushed_LogViewUpdatesWithoutOperatorAction`
- **Seams:** S-CP-002
- **Rules:** R-CLI-001

### B-CLI-011: TUI streams reconnect and close cleanly

The TUI reconnects a dropped stream with exponential back-off and cancels every stream when the job is deselected.

- **Proven by:** `test:TuiJobDetail_LiveDataStreaming_DslTests.TuiJobDetail_WhenSseConnectionDrops_LogViewReconnectsWithExponentialBackOff`, `test:TuiJobDetail_LiveDataStreaming_DslTests.TuiJobDetail_WhenJobDeselected_AllSseSubscriptionsAreCancelledAndNoEventsDelivered`
- **Rules:** R-CLI-001

### B-CLI-012: TUI diagnostics mode

Tab switches the TUI log view to diagnostics, which streams records with a level token on each line.

- **Proven by:** `test:TuiLogView_DiagnosticsToggle_DslTests.TuiLogView_WhenTabPressedInProgressMode_SwitchesToDiagnosticsModeAndStreamsDiagnostics`, `test:TuiLogView_DiagnosticsToggle_DslTests.TuiLogView_WhenDiagnosticWarningRecordPushed_LineAppearsWithLevelToken`

### B-CLI-013: TUI opens on a named job

`tui --job <id>` opens with that job selected and populated, and an unknown ID exits with a clear error.

- **Proven by:** `test:TuiDirectJump_DslTests.TuiDirectJump_WhenJobFlagProvided_JobRowIsPreSelectedAndPanelsPopulatedOnLaunch`, `test:TuiDirectJump_DslTests.TuiDirectJump_WhenJobIdIsUnknown_TuiExitsWithClearErrorMessage`

### B-CLI-014: TUI is a viewer

When the control plane is unreachable the TUI exits with an actionable error naming the URL; with no URL it uses the default local URL.

- **Proven by:** `test:TuiJobList_DslTests.TuiCommand_WhenControlPlaneUnreachable_ExitsWithActionableErrorShowingUrl`, `test:TuiJobList_DslTests.TuiCommand_WhenNoUrlConfigured_ConnectsToDefaultLocalhostUrl`
- **Rules:** R-CLI-004

### B-CLI-015: Submission prints the job ID and control plane URL

Job submission prints the job ID, then the control plane URL, on separate labelled lines; a failure names the attempted URL.

- **Proven by:** `test:PrintJobSubmittedTests.PrintJobSubmitted_WritesJobIdLine`, `test:PrintJobSubmittedTests.PrintJobSubmitted_WritesControlPlaneUrlLine`, `test:PrintJobSubmittedTests.PrintJobSubmitted_JobIdLineAppearsBeforeControlLine`, `test:PrintJobSubmittedTests.SubmissionFailure_ShowsAttemptedUrl_InErrorOutput`
- **Seams:** S-CP-004

### B-CLI-016: Dependency report location

`discovery dependencies` writes its CSV to the current directory, or to `--output` when given.

- **Proven by:** `test:DiscoveryDependenciesTests.CliCommand_DiscoveryDependencies_WritesDefaultCsvToCurrentDirectory`, `test:DiscoveryDependenciesTests.CliCommand_DiscoveryDependencies_CustomOutputPath_WritesToSpecifiedPath`

### B-CLI-017: Empty dependency report keeps its header

With no external links, `discovery dependencies` still writes a header-only CSV.

- **Proven by:** `test:DiscoveryDependenciesTests.CliCommand_DiscoveryDependencies_NoExternalLinks_WritesHeaderOnlyCsv`

### B-CLI-018: Cross-organisation links are flagged

`discovery dependencies` reports cross-organisation links with a warning and an action-required marker.

- **Proven by:** `test:DiscoveryDependenciesTests.CliCommand_DiscoveryDependencies_CrossOrgLinks_ShowsWarningAndActionRequired`
