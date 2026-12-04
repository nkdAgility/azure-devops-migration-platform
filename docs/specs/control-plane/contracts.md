---
kind: contracts
system: control-plane
prefix: CP
---

# Control plane contracts

### S-CP-001: Worker event channel

The one transport for every agent-to-control-plane telemetry and terminal signal.

- **Owner:** system:control-plane, `src/DevOpsMigrationPlatform.ControlPlane/Controllers/WorkerEventsController.cs`
- **Consumers:** system:agent (`UnifiedWorkerEventWriter`, `ControlPlaneLoggerProvider`, `ControlPlaneTelemetryTimer`, `AgentWorkerBase`)
- **Kind:** http
- **Surface:**

  | Verb | Route | Request | Response |
  |---|---|---|---|
  | POST | `/workers/{workerId}/events` | `WorkerEventBatch` (workerId, leaseId, `WorkerEvent` list of seq, timestamp, kind, payload) | `200 WorkerEventAck` (lastAcceptedSeq), `400` workerId mismatch, `404` unknown lease |

- **Guarantees:**
  1. `kind` is a `WorkerEventKind`: heartbeat, progress, diagnostic, metrics, snapshot, tasks or terminal, serialised as camelCase strings.
  2. The control plane rejects a batch whose route workerId differs from the body, and resolves the job only through the lease.
  3. A terminal event is flushed at once, without waiting for the batch timer.
  4. A batch closes at 50 events or 500 ms, whichever comes first.
  5. Delivery is acknowledged; a failed batch is retried up to 5 times with exponential backoff, waits 2 s on HTTP 429, and is logged when finally dropped.
  6. Progress also goes to the package through the agent's package sink, so the package keeps its own record.
- **Forbidden:** any agent-originated POST other than `/workers/{workerId}/events` and the lease heartbeat (S-CP-003); `ControlPlaneProgressSink`; `ControlPlaneTelemetryClient`; an HTTP call inside `ControlPlaneLoggerProvider`; workers that inject `UnifiedWorkerEventWriter` instead of its port.
- **Checked by:** `test:AbstractionsPortArchitectureTests.Workers_DoNotInjectConcreteUnifiedWorkerEventWriter`, `test:AbstractionsPortContractTests.CoreAgentServices_ResolveWorkerEventWriterPort_ToTheSingletonChannel`
- **Source:** ADR-0020

### S-CP-002: Job read stream

The one way the CLI and TUI read a job's progress, diagnostics, task list and counters.

- **Owner:** system:control-plane, `src/DevOpsMigrationPlatform.ControlPlane/Controllers/JobStreamController.cs`
- **Consumers:** system:cli
- **Kind:** http
- **Surface:**

  | Verb | Route | Request | Response |
  |---|---|---|---|
  | GET | `/jobs/{jobId}/stream?from={seq}` | none | SSE: progress and diagnostics replayed from seq, then live |
  | GET | `/jobs/{jobId}/bootstrap` | none | latest snapshot, task list and resume seq |
  | GET | `/jobs/{jobId}/telemetry` | none | `200 JobMetrics`, `204` none yet, `400` bad id |
  | GET | `/jobs/{jobId}/progress`, `/diagnostics`, `/snapshot`, `/tasks` | none | point reads of the same stores; `/progress` and `/diagnostics` also serve an SSE follow mode |

- **Guarantees:**
  1. The stream sends a heartbeat comment every 15 s and ends with `event: job-ended` or `event: job-failed`.
  2. Progress and diagnostic stores are append-only per job and stop accepting at `MaxEventsPerJob` and `MaxRecordsPerJob` (default 50,000) with a warning.
  3. Counters the CLI shows come from `/telemetry` or `/bootstrap`, never from OTel metrics or an in-process sink.
  4. `/stream` and `/progress` answer an unauthenticated caller with `403`; the Development environment stamps every request as authenticated.
- **Forbidden:** a client streaming route other than `/stream` and the two follow modes above; the CLI or TUI reading progress from an in-process `IProgressSink`.
- **Checked by:** `test:ProgressControllerDslTests.GetProgress_UnauthenticatedCaller_Returns403`, `test:JobProgressStoreDslTests.AppendOnlyLog_AtSafetyCap_RetainsExistingAndDiscardsNew`, `test:TelemetryControllerDslTests.GetTelemetry_WhenNoMetricsPushed_Returns204`, `test:JobExecutionPlanDslTests.Bootstrap_WhenAgentPushedPlan_ReturnsPlanWithOrderedTasks`
- **Source:** ADR-0006, ADR-0020

### S-CP-003: Lease

How an agent obtains a job and proves it is alive.

- **Owner:** system:control-plane, `src/DevOpsMigrationPlatform.ControlPlane/Controllers/AgentLeaseController.cs`
- **Consumers:** system:agent (`AgentWorkerBase`, `JobAgentWorker`, `TfsJobAgentWorker`)
- **Kind:** http
- **Surface:**

  | Verb | Route | Request | Response |
  |---|---|---|---|
  | GET | `/agents/lease?capabilities={ConnectorType,...}` | long-poll, 30 s | `200 AgentLeaseResponse` (leaseId, `Job`), `204` no job |
  | POST | `/agents/lease/{leaseId}/heartbeat` | none | `204`, `404` unknown lease |

- **Guarantees:**
  1. A job is leased to one agent, and only to an agent whose capabilities cover every connector in the job; a job with no connectors matches any agent.
  2. The agent sets its active lease and package state before dispatch and clears them after completion or failure.
  3. The agent sends a heartbeat every 15 s alongside execution; the control plane records it as liveness only, and a lease is held until a terminal event.
- **Forbidden:** job completion or failure signalled outside S-CP-001.
- **Checked by:** `test:AgentWorkerBaseLeaseCoordinationTests.ExecuteAsync_WhenJobDispatchThrows_ClearsActiveLeaseAndPackageState`, `test:JobStoreStateTests.SetState_Leased_TransitionsFromQueued`
- **Source:** ADR-0004, ADR-0020

### S-CP-004: Job submission

How the CLI hands a job to the control plane and lists jobs.

- **Owner:** system:control-plane, `src/DevOpsMigrationPlatform.ControlPlane/Controllers/JobsController.cs`
- **Consumers:** system:cli
- **Kind:** http
- **Surface:**

  | Verb | Route | Request | Response |
  |---|---|---|---|
  | POST | `/jobs` | `Job` | `201 SubmitJobResponse` (jobId), `400` missing jobId |
  | GET | `/jobs` | none | `JobSummary` array (id, kind, state, submitter, submitted time) |
  | GET | `/jobs/{jobId}` | none | `200 Job`, `400` bad id, `404` unknown |

- **Guarantees:**
  1. A submitted job is enqueued in state Queued.
  2. `Job.ConfigPayload` is carried to the leasing agent unchanged.
- **Checked by:** `test:JobSubmissionDslTests.Enqueue_ExportJob_IsInQueuedState`, `test:JobSubmissionDslTests.DequeueAsync_AfterSubmittingExportJob_ReturnsMatchingJob`
- **Source:** ADR-0004, ADR-0008, ADR-0009
