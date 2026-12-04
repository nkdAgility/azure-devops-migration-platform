---
kind: behaviour
system: control-plane
prefix: CP
---

# Control plane behaviour

### B-CP-001: Per-job stores stop at their cap

When a job's diagnostics or progress store reaches its cap, it keeps the records it has and discards further ones.

- **Proven by:** `test:DiagnosticLogStoreTests.Add_WhenSafetyCapReached_RetainsExistingAndDiscardsFurtherRecords`, `test:JobProgressStoreDslTests.AppendOnlyLog_AtSafetyCap_RetainsExistingAndDiscardsNew`
- **Seams:** S-CP-002/G2

### B-CP-002: Followers of an ended job complete at once

A subscriber to a job that has already ended is completed immediately.

- **Proven by:** `test:DiagnosticLogStoreTests.Subscribe_WhenJobAlreadyCompleted_CompletesSubscriberImmediately`, `test:JobProgressStoreDslTests.CompleteJobBeforeAppend_LateSubscriber_ChannelIsImmediatelyCompleted`
- **Seams:** S-CP-002/G1

### B-CP-003: Diagnostics are filtered by level

The control plane discards records below its deployment minimum level and returns only records at or above a requested level.

- **Proven by:** `test:DiagnosticLogStoreTests.Add_WhenRecordIsBelowDeploymentMinimumLevel_DiscardsRecordBeforeBuffering`, `test:DiagnosticLogStoreTests.GetSnapshot_WhenLevelFilterIsProvided_ReturnsRecordsAtOrAboveRequestedLevel`
- **Seams:** S-CP-002

### B-CP-004: Live diagnostics follow and replay

A live subscriber receives each new diagnostic record as it arrives, and a reconnecting subscriber has recent records replayed.

- **Proven by:** `test:DiagnosticLogStoreTests.Subscribe_WhenRecordIsAdded_NotifiesLiveSubscriberWithoutPollingSnapshot`, `test:DiagnosticLogStoreTests.DiagnosticsPanel_WhenReconnected_ReplaysRecentRecordsFromRingBuffer`
- **Seams:** S-CP-002
- **Rules:** R-CP-004

### B-CP-005: Job lifecycle states

A submitted job starts Queued and moves through Leased and Running to Completed or Failed.

- **Proven by:** `test:JobStoreStateTests.Enqueue_SetsInitialStateToQueued`, `test:JobStoreStateTests.SetState_Leased_TransitionsFromQueued`, `test:JobStoreStateTests.SetState_Running_TransitionsFromLeased`, `test:JobStoreStateTests.SetState_Completed_TransitionsFromRunning`, `test:JobStoreStateTests.SetState_Failed_TransitionsFromRunning`
- **Seams:** S-CP-003, S-CP-004/G1
- **Rules:** R-CP-006

### B-CP-006: Job state changes raise lifecycle metrics

Moving a job to Running raises one job-started metric, and moving it to Completed or Failed raises the matching metric with its duration or reason.

- **Proven by:** `test:JobLifecycleDslTests.SetState_QueuedToRunning_RaisesJobStartedMetric`, `test:JobLifecycleDslTests.SetState_RunningToCompleted_RaisesJobCompletedMetricAndRecordsDuration`, `test:JobLifecycleDslTests.SetState_RunningToFailed_RaisesJobFailedMetricAndRecordsReason`, `test:JobLifecycleDslTests.SetState_MultipleRunningUpdates_PreservesRunningStateAndRaisesJobStartedOnce`
- **Rules:** R-ALL-006

### B-CP-007: Job metrics keep unset values as null

`JobMetrics` serialises with camelCase names and keeps unset optional values as null, so clients tell "not measured" from zero.

- **Proven by:** `test:MetricSnapshotSerializationTests.RoundTrip_NullOptionalProperties_SerializesCorrectly`, `test:MetricSnapshotSerializationTests.Serialize_UsesCamelCasePropertyNames`
- **Seams:** S-CP-002

### B-CP-008: Task lists survive partial updates

A task update for an unknown task id leaves the other tasks unchanged, and an update without a known total keeps the stored total.

- **Proven by:** `test:InMemoryJobTaskStoreTests.UpdateTask_UnknownTaskId_OtherTasksUnchanged`, `test:InMemoryJobTaskStoreTests.UpdateTask_KnownTotalNull_PreservesExistingValue`, `test:TaskAttributionDslTests.TaskStatus_WhenEventHasNoTaskId_OtherTasksUnchanged`
- **Seams:** S-CP-001/G1, S-CP-002

### B-CP-009: Bootstrap returns the pushed plan

After an agent pushes its plan, bootstrap returns the tasks in plan order; before that it returns no tasks.

- **Proven by:** `test:JobExecutionPlanDslTests.Bootstrap_WhenAgentPushedPlan_ReturnsPlanWithOrderedTasks`, `test:JobExecutionPlanDslTests.Bootstrap_BeforePlanPushed_ReturnNullTasks`
- **Seams:** S-CP-002
