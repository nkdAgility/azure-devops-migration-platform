---
kind: behaviour
system: connectors
prefix: CNX
---

# Connector behaviour

### B-CNX-001: Work item enumeration stays under the WIQL result limit

Enumeration walks date windows backward and halves any window that reaches the WIQL result limit before yielding it, falling back to a finer split when the smallest window still overflows.

- **Proven by:** `test:WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_WindowsWalkBackward_EndEqualsStartOfPrevious`, `test:WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_WindowAtLimit_HalvesAndRetries_NoYieldForOversizeWindow`, `test:WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_MinWindowOverflows_FallsToLevel2_YieldsWindows`
- **Seams:** S-CNX-003/G5
- **Rules:** R-CNX-004

### B-CNX-002: Transient Azure DevOps failures are retried

HTTP and SDK calls retry on 429 and 5xx and throw once retries are used up; other errors are not retried.

- **Proven by:** `test:RetryPolicyTests.HttpRetryPolicy_RetriesThreeTimes_WhenConsecutive5xx`, `test:RetryPolicyTests.SdkRetryPolicy_Throws_AfterExhaustingRetries`, `test:RetryPolicyTests.SdkRetryPolicy_DoesNotRetry_OnUnrelatedExceptions`
- **Rules:** R-CNX-006

### B-CNX-003: A Simulated job runs end to end offline

A job with a Simulated source and target exports, imports, migrates and resumes a resubmitted export without any external system.

- **Proven by:** `test:SimulatedMigrationCommandTests.Queue_Migrate_Sim_ProducesPackageWithRevisions`, `test:SimulatedMigrationCommandTests.Queue_Import_Sim_AcceptsWorkItems`, `test:SimulatedMigrationCommandTests.Queue_Export_Sim_ReSubmitWithoutForce_Resumes`
- **Rules:** R-CNX-016, R-CON-010

### B-CNX-004: The Simulated source is deterministic and streams

The Simulated source yields the same revisions for the same configuration, one at a time, and stops on cancellation.

- **Proven by:** `test:SimulatedWorkItemRevisionSourceTests.GetRevisionsAsync_RevisionsAreDeterministic`, `test:SimulatedWorkItemRevisionSourceTests.GetRevisionsAsync_StreamsExpectedCount`, `test:SimulatedWorkItemRevisionSourceTests.GetRevisionsAsync_CancellationToken_StopsStream`
- **Rules:** R-CNX-018, R-CON-004

### B-CNX-005: Simulated inventory writes inventory for the generated projects

Inventory against a Simulated source discovers the generator's projects and writes the inventory artefacts.

- **Proven by:** `test:SimulatedMigrationCommandTests.Queue_Inventory_Sim_WritesInventoryArtefacts`, `test:SimulatedProjectDiscoveryServiceTests.DiscoverProjectsAsync_GeneratorWithProjects_ReturnsProjectList`
- **Rules:** R-CNX-016

### B-CNX-006: The Simulated target records writes without external calls

The Simulated target assigns sequential IDs, reports what it has received and emits one progress event per work item.

- **Proven by:** `test:SimulatedWorkItemTargetTests.CreateWorkItemAsync_AssignsSequentialIds`, `test:SimulatedWorkItemTargetTests.WorkItemExistsAsync_ReturnsFalseBeforeCreate_ThenTrueAfterCreate`, `test:SimulatedImportTests.ImportAsync_EmitsOneProgressEvent_PerWorkItem`
- **Rules:** R-CNX-019, R-CNX-020

### B-CNX-007: Scoped fetch streams per batch and filters

The fetch service yields work items batch by batch and drops items that fail the filter, on Azure DevOps and TFS.

- **Proven by:** `test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_TwoWindows_StreamsItemsPerBatch`, `test:TfsWorkItemFetchServiceTests.TfsWorkItemFetchService_FilterExclusion_OnlyMatchingTypeYielded`
- **Seams:** S-CNX-003/G1
- **Rules:** R-CNX-004

### B-CNX-008: Scoped fetch requests only declared fields

The fetch service requests and returns only the declared fields on Azure DevOps and TFS, and rejects an empty field list.

- **Proven by:** `test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_FieldProjection_PassedToGetWorkItemsAsync`, `test:TfsWorkItemFetchServiceTests.TfsWorkItemFetchService_FieldProjection_OnlyRequestedFieldsIncluded`, `test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_EmptyFields_ThrowsArgumentException`
- **Seams:** S-CNX-003/G2

### B-CNX-009: Scoped fetch never expands relations

The Azure DevOps fetch service never asks for relation expansion.

- **Proven by:** `test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_NeverPassesRelationsExpand_ToGetWorkItemsAsync`
- **Seams:** S-CNX-003/G2

### B-CNX-010: Scoped fetch honours cancellation

The Azure DevOps fetch service passes the caller's cancellation token to every service call.

- **Proven by:** `test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_CancellationToken_Propagated`
- **Seams:** S-CNX-003

### B-CNX-011: The Simulated resolution strategy is the null strategy

The Simulated connector returns the null resolution strategy when none is configured and rejects an explicit one.

- **Proven by:** `test:SimulatedResolutionStrategyFactoryTests.CreateAsync_WhenStrategyIsEmpty_ReturnsNullResolutionStrategy`, `test:SimulatedResolutionStrategyFactoryTests.CreateAsync_WhenStrategyIsExplicit_ThrowsInvalidOperationException`
- **Rules:** R-CNX-016

### B-CNX-012: Enumeration resumes from a saved token

With resume on and a saved token, enumeration continues after the saved position and skips the unbounded probe; without a token it starts fresh.

- **Proven by:** `test:ResumableBatchingCursorDslTests.FetchAsync_WithSavedToken_YieldsOnlyItemsAfterSavedPosition`, `test:ResumableBatchingCursorDslTests.FetchAsync_NoSavedToken_StartsFromBeginningWithoutError`, `test:WorkItemQueryWindowStrategyTests.EnumerateWindowsAsync_ResumeEnabled_WithToken_SkipsUnboundedProbe`
- **Seams:** S-CNX-003/G3
- **Rules:** R-CON-005

### B-CNX-013: Resume is rejected when the query changes

A saved token carries a query fingerprint that ignores whitespace and parameter order; a mismatch returns a rejected decision before any fetch.

- **Proven by:** `test:ResumableBatchingContractTests.Compute_DifferentWhitespace_SameFingerprint`, `test:ResumableBatchingContractTests.Compute_ParameterOrder_DoesNotAffectFingerprint`, `test:ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_FingerprintMismatch_ReturnsRejected`, `test:ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_PreCheck_ReturnsDecisionWithoutFetchingItems`
- **Seams:** S-CNX-003/G4

### B-CNX-014: A finished enumeration emits a completion checkpoint

When all windows are processed, the enumeration emits a completion checkpoint.

- **Proven by:** `test:ResumableBatchingCursorDslTests.FetchAsync_WhenAllWindowsProcessed_EmitsCompletionCheckpoint`, `test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_ResumeEnabled_EmitsCompletionCheckpoint`
- **Seams:** S-CNX-003/G3
- **Rules:** R-CON-005

### B-CNX-015: The resume boundary is inclusive

Resuming includes items whose changed date equals the saved date.

- **Proven by:** `test:ResumableBatchingCursorDslTests.FetchAsync_BoundaryClusterSameChangedDate_AllItemsProcessed`
- **Seams:** S-CNX-003/G3

### B-CNX-016: Duplicates from overlapping windows pass through

Enumeration yields duplicate IDs from overlapping windows and leaves de-duplication to the caller.

- **Proven by:** `test:ResumableBatchingCursorDslTests.FetchAsync_OverlappingWindows_YieldsDuplicateIdsWithoutSuppression`
- **Seams:** S-CNX-003/G3

### B-CNX-017: Enumeration tolerates drift and size

Items re-dated after an interruption are still processed, and more than 20,000 items enumerate without exceeding the WIQL limit.

- **Proven by:** `test:ResumableBatchingCursorDslTests.FetchAsync_ItemsReDateAfterInterruption_AllOriginalAndRedatedItemsProcessed`, `test:ResumableBatchingCursorDslTests.FetchAsync_MoreThan20000Items_EnumeratesWithoutExceedingWiqlLimit`
- **Seams:** S-CNX-003/G5
- **Rules:** R-CON-004

### B-CNX-018: Simulated identity and team sources are deterministic

Simulated identity and team sources return the same data on every run, including a default team.

- **Proven by:** `test:SimulatedIdentitySourceTests.EnumerateIdentitiesAsync_ReturnsDeterministicIdentities`, `test:SimulatedTeamSourceTests.EnumerateTeamsAsync_ReturnsDeterministicTeams`, `test:SimulatedTeamSourceTests.EnumerateTeamsAsync_ContainsDefaultTeam`
- **Rules:** R-CNX-018

### B-CNX-019: Ephemeral projects are torn down even when the run fails

Once an ephemeral project is created, teardown is attempted whatever the outcome of the work run against it.

- **Proven by:** `test:ProjectLifecycleServiceTests.ExecuteWithGuaranteedTeardownAsync_AttemptsTeardownWhenExecutionFails`, `test:ProjectLifecycleServiceTests.EphemeralLifecycle_TeardownIsAttemptedWhenTestExecutionFails`

### B-CNX-020: Every connector creates and tears down ephemeral projects

The Azure DevOps, TFS and Simulated lifecycle providers each create and tear down an ephemeral project.

- **Proven by:** `test:AzureDevOpsProjectLifecycleServiceTests.CreateAndTeardown_ReturnSuccessfulLifecycleOutcomes`, `test:TfsProjectLifecycleServiceTests.CreateAndTeardown_ReturnSuccessfulOutcome`, `test:SimulatedProjectLifecycleServiceTests.CreateThenTeardown_Succeeds`
- **Rules:** R-CNX-001

### B-CNX-021: Ephemeral project names do not collide

Generated project names are unique across parallel runs.

- **Proven by:** `test:ProjectLifecycleNameGeneratorTests.Generate_CreatesCollisionResistantNamesAcrossParallelRuns`

### B-CNX-022: Each lifecycle run leaves a record

A lifecycle record captures create and teardown outcomes, the failure or blocking reason, and partial cleanup.

- **Proven by:** `test:ProjectLifecycleRecordTests.Record_AllowsBlockingReasonAndPartialCleanupDetails`, `test:ProjectLifecycleRecordTests.CreateFailed_CapturesFailureReasonAndSkippedTeardown`

### B-CNX-023: Teardown refuses projects the run did not create

Teardown blocks deletion of a project not created by the current run.

- **Proven by:** `test:ProjectLifecycleServiceTests.TeardownAsync_BlocksForeignProjectDeletion`

### B-CNX-024: A failed project creation returns a failed record at once

When provisioning fails, creation returns a failed record immediately and no teardown is attempted.

- **Proven by:** `test:AzureDevOpsProjectLifecycleServiceTests.Create_WhenProvisioningFails_ReturnsFailedRecordImmediately`, `test:ProjectLifecycleRecordTests.CreateFailed_CapturesFailureReasonAndSkippedTeardown`

### B-CNX-025: Identity adapters look up target candidates

The Simulated and Azure DevOps adapters find target candidates by UPN, case-insensitively, and by display name; the TFS adapter returns no candidates and logs a warning.

- **Proven by:** `test:SimulatedIdentityAdapterTests.FindByUpnAsync_CaseInsensitive`, `test:SimulatedIdentityAdapterTests.FindByDisplayNameAsync_ExactMatch_ReturnsTargetCandidate`, `test:AzureDevOpsIdentityAdapterSystemTests.FindByUpnAsync_Live_ReturnsMatchingCandidate`, `test:TfsIdentityAdapterTests.FindByUpnAsync_ReturnsEmpty_AndLogsWarning`
- **Seams:** S-CNX-001/G3

### B-CNX-026: Optional capabilities follow each connector's declaration

Simulated and Azure DevOps declare the team and comment capabilities; TFS declares none, so board configuration export is skipped and the board adapter makes no target calls when a capability is absent.

- **Proven by:** `test:ConnectorCapabilityTests.SimulatedAndAzureDevOpsConnectors_DeclareTeamAndCommentCapabilities`, `test:ConnectorCapabilityTests.TfsProvider_AlwaysReturnsFalseForAllFlags`, `test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport`, `test:SimulatedBoardAdapterImportTests.Import_WhenCapabilityAbsent_MakesNoTargetCalls`
- **Seams:** S-CNX-002/G1, S-CNX-002/G2

### B-CNX-027: Every target removes the links a revision names

Each work-item target removes the links named in `ApplyRevisionAsync`'s `removedLinks` in the same save, before any adds. Azure DevOps emits `remove` on `/relations/{index}` (highest index first), TFS removes the matching `Links` entries before its save, and Simulated removes them from its tracked links.

- **Proven by:** `test:SimulatedWorkItemTargetCreateFromRevisionTests.ApplyRevisionAsync_RemovesNamedLinks_AndKeepsTheRest`, `test:SimulatedWorkItemTargetCreateFromRevisionTests.ApplyRevisionAsync_ChildReParented_EndsWithOnlyTheNewParent`, `test:AzureDevOpsWorkItemTargetTests.ApplyRevisionAsync_RemovesNamedLinks_InTheSameSave`
- **Rules:** R-CON-010
- **Source:** ADR-0037
