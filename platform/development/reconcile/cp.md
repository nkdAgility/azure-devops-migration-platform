# Reconcile: control plane, telemetry, security (area CP)

Worktree HEAD of `228-adopt-nkda-speckit`. Paths below are repo-relative; `.agents/` prefix omitted for source files.
Evidence was read from code; "absent" means a repo-wide `rg` over `src/` returned no match.

## 1. Coverage

| Source file | Stmts | keep | correct | change code | drop | merge |
|---|---|---|---|---|---|---|
| 20-guardrails/domains/control-plane-rules.md | 34 | 12 | 8 | 4 | 6 | 4 |
| 20-guardrails/domains/observability-requirements.md | 20 | 9 | 5 | 1 | 2 | 3 |
| 20-guardrails/domains/security-rules.md | 14 | 6 | 3 | 1 | 1 | 3 |
| 20-guardrails/domains/data-sovereignty-rules.md | 12 | 4 | 2 | 0 | 1 | 5 |
| 10-contracts/specs/observability-transport-contract.md | 15 | 11 | 2 | 0 | 0 | 2 |
| 10-contracts/specs/lease-coordination-contract.md | 5 | 3 | 0 | 0 | 0 | 2 |
| 30-context/domains/telemetry-model.md | 11 | 2 | 4 | 0 | 3 | 2 |
| 30-context/domains/control-plane-concept.md | 17 | 3 | 2 | 1 | 9 | 2 |
| 30-context/domains/job-lifecycle.md | 13 | 4 | 1 | 0 | 4 | 4 |
| 30-context/domains/entitlements-model.md | 11 | 0 | 1 | 0 | 10 | 0 |
| 30-context/domains/data-classification-summary.md | 7 | 2 | 1 | 0 | 0 | 4 |
| **Total** | **159** | **56** | **29** | **7** | **36** | **31** |

## 2. Statement table

Legend: K keep, C correct, X change the code, D drop, M merge.

### control-plane-rules.md (titled "Aspire Integration Guardrails"; most content is platform/hosting, not CP)

| Line | Statement | V | Evidence | Target | Note |
|---|---|---|---|---|---|
| 10 | AppHost project exists | K | `src/DevOpsMigrationPlatform.AppHost/Program.cs` | R-PLT-001 | lexicon-style; folded into one "deployable projects" rule |
| 11 | ServiceDefaults project exists | K | `src/DevOpsMigrationPlatform.ServiceDefaults/Extensions.cs:26` | R-PLT-001 | |
| 12 | ControlPlane = library (API, job state, lease, EF Core) | C | `ControlPlaneHost.csproj:10` refs it; no EF Core lease store verified (`Jobs/IJobStore.cs` in-memory dequeue) | CP README "Is" | Drop "EF Core" unless verified; architecture prose, not rule |
| 13 | ControlPlaneHost = deployable host, manages agent lifecycle | K | `ControlPlaneHost/AgentLifecycle/AgentLifecycleService.cs:41` | CP README | |
| 14 | MigrationAgent = worker service | K | `MigrationAgent/Program.cs:26` | AGT README | |
| 15 | CLI starts ControlPlaneHost via LocalStackHost/ChildProcessHost | K | `CLI.Migration/LocalStackHost.cs:27`, `ChildProcessHost.cs:29` | R-PLT-003 | |
| 16 | TfsMigrationAgent net481, spawned by AgentLifecycleService, not in AppHost | K | `TfsMigrationAgent/AGENTS.md:12`; AppHost has no Tfs ref | R-PLT-002 | |
| 19 | CLI/Tfs agent not AppHost resources | M | dup of 102 | R-PLT-002 | |
| 20 | Single AppHost | K | one `*.AppHost` project | R-PLT-001 | |
| 21 | No custom health/metrics endpoints bypassing ServiceDefaults | M | dup of 106/107 | R-PLT-004 | |
| 22 | No hardcoded URLs in agent/CPHost (service discovery) | X | `MigrationAgent/Program.cs:31-34` and `TfsMigrationAgent/Program.cs:82` fall back to `http://localhost:5100`; agents read `ControlPlane:BaseUrl` config, not Aspire discovery | R-PLT-005 | Work item: either remove literal fallbacks or reword rule to "base URL from configuration, one default constant". Recommend reword (see C proposal) + single constant |
| 23 | No .NET 10 ref to TfsMigrationAgent | M | dup of 103; true (`rg ProjectReference.*TfsMigrationAgent src` = 0) | R-PLT-002 | |
| 24 | Only canonical process launch paths incl. `ContainerAgentLauncher` (cloud) | C | `ContainerAgentLauncher` absent from `src/` | R-PLT-003 | Remove ContainerAgentLauncher or raise backlog item for cloud launcher |
| 30 | Every service calls AddServiceDefaults; no business logic in it | C | Called in `MigrationAgent/Program.cs:26`, `ControlPlaneHost/Program.cs:36` with service name; not in TfsMigrationAgent (net481 cannot) | R-PLT-004 | Scope to net10 hosts |
| 36 | Standalone: CLI→CP on localhost:5100 | K | `ControlPlaneHost/Program.cs:10`, AppHost `Program.cs:63` | R-PLT-003 | |
| 37 | Hosted: CLI reads EnvironmentOptions.ControlPlane.BaseUrl | K | `CLI.Migration/Options/EnvironmentOptions.cs` | R-PLT-003 | |
| 38 | Agent uses `http://controlplane` Aspire discovery | C | absent; agent uses `ControlPlane:BaseUrl` (`MigrationAgent/Program.cs:31`) | R-PLT-005 | |
| 39 | Forbidden `configuration["ControlPlaneUrl"]` | D | key does not exist; agents use `ControlPlane:BaseUrl` by design | — | rule targets a retired key |
| 45 | CLI does not invoke AppHost at runtime | M | → 111 | R-PLT-003 | |
| 47 | AppHost includes Postgres, Azurite, CPHost on 5100, agent with replicas | C | `AppHost/Program.cs:55,63,73` (AddAzureStorage, WithHttpEndpoint 5100, AddPostgres) | PLT architecture | Composition fact, not rule; move to platform architecture "Parts" |
| 49 | AppHost excludes CLI, domain refs, custom containers, secrets | M | → R-PLT-002 / R-ALL-010 | | |
| 55-57 | Storage schemes file/Azurite/Blob; MI or SAS | D | package storage belongs to PKG reconcile | — | hand to PKG area |
| 63 | CP telemetry events list; all via OTel; no Console.WriteLine; no sensitive data; bounded span names | C | `Console.Write` absent in MigrationAgent/ControlPlane; span names e.g. `discovery.dependencies` (`DependencyOrchestrator.cs:79`) | R-AGT-OBS-001, R-ALL-011 | Event list is design prose; keep the "no console / bounded span names" as rule |
| 69 | Local: `dotnet run -- queue` with no AppHost | M | → 111 | R-PLT-003 | |
| 70 | Cloud: azd → Container Apps + PG Flexible + Blob + MI + KV | X | `infra/` has only `test-env/main.bicep`; no azd cloud template, no KEDA | backlog | Either build cloud infra or drop as aspiration; Martin to decide (Q-CP-3) |
| 76-77 | Local User Secrets; cloud Key Vault | M | → R-ALL-010 (security 4) | R-ALL-010 | |
| 83 | `.WithReplicas(N)` for lease competition | K | AppHost uses WithReplicas (rg hit in `AppHost/Program.cs`) | PLT architecture | prose |
| 84 | KEDA, min1/max10; no multi-CP without distributed lock | X | no KEDA in `infra/`; single CP is true (in-memory `JobProgressStore`) | R-CP-007 + backlog | Keep "single CP instance" rule; KEDA is backlog |
| 90 | CLI: standalone, validate before submit, status via CP API | C | `ControlPlaneClient.cs:118,227,306` | R-CLI (handoff) + R-CP-006 | belongs to CLI reconcile; CP part is R-CP-006 |
| 92 | CLI must not be in AppHost, use discovery, run engine, ref Tfs | M | → R-PLT-002, R-CON (CLI no execution) | | |
| 94 | Tfs agent polls `?capabilities=TeamFoundationServer`, IModule, IPackageAccess, unified channel | K | `TfsJobAgentWorker.cs:97`; ADR-0020 | S-CP-003, S-CP-001 | doc comments at `TfsJobAgentWorker.cs:48` and `TfsMigrationAgentServiceExtensions.cs:88` say `tfs` — code-comment drift, trivial fix |
| 96 | Tfs agent: no AppHost, no net10 refs, no CLI-arg credentials | M | → R-PLT-002, R-ALL-009 | | |
| 102-111 | Prohibited list (11 items) | M/D | duplicates above; "secrets in long-term env vars" contradicts security 2 (`$ENV:` tokens) | | 104 "spawning TFS subprocess from CLI" → R-PLT-002; others merged; env-var clause dropped |
| 112 | No migration logic in in-process CP host in CLI | K | ADR-0004; `ControlPlane/AGENTS.md:7` | R-CON (Constitution 3) | merge into constitution item 3 |
| 118 | Final rule: topology lifecycle table | D | restates 15/24/36-37 | — | becomes PLT architecture prose |

### observability-requirements.md

| Line | Statement | V | Evidence | Target | Note |
|---|---|---|---|---|---|
| 7 | Every module op starts an Activity span | K | `DependencyOrchestrator.cs:79` | R-AGT-OBS-001 | no automated check found → review |
| 10 | Span name `{operation}.{subject}` | K | same | R-AGT-OBS-001 | |
| 11 | Span has `module` tag | K | review | R-AGT-OBS-001 | |
| 12-13 | High-card tags only in traces, Customer-classified; metric dims low-card | C | Classification is an ambient scope, not a tag: `DataClassificationScope.Begin(DataClassification.Customer)` (`Abstractions/Telemetry/DataClassificationScope.cs:34`); filter is logs-only (`DataClassificationLogProcessor.cs:30`) | R-ALL-012 | traces are NOT filtered by code — see Q-CP-5 |
| 17-23 | Every module calls `IMigrationMetrics.RecordAttempt/Completion/Error/Duration`, in-flight | C | `IMigrationMetrics` absent; real port is `IPlatformMetrics` with per-concern methods + `IncrementInFlight/DecrementInFlight` (`Abstractions.Agent/Telemetry/IPlatformMetrics.cs`) | R-AGT-OBS-002 | |
| 25 | New `MigrationCounters` counter has a row in `QueueCommand.BuildProgressRenderable` | K | `CLI.Migration/Commands/QueueCommand.cs:1911` | R-CLI-handoff | CLI owner |
| 31-36 | Info start/complete, Warning skips/zero, Debug item, Error failures; zero-count Warning | K | review only | R-AGT-OBS-003 | |
| 42-44 | ProgressEvent at start, per item or ≤50, at end | K | review | R-AGT-OBS-004 | |
| 46 | `IProgressSink?` optional injection | K | review | R-AGT-OBS-004 | |
| 48 | `ProgressEvent.Metrics` only from net481; net10 sets null | M | dup telemetry-model 36 | R-AGT-OBS-004 | |
| 52-54 | Fetch/discovery callers pass non-null `IProgress<int>` | K | review | R-AGT-OBS-005 | |
| 56 | Null allowed list (InventoryService, CatalogService, TfsJobAgentWorker, tests) | K | review | R-AGT-OBS-005 | |
| 58 | No IProgressSink in infrastructure | K | review | R-AGT-OBS-005 | |
| 62 | CLI/TUI read progress from CP API, not in-process sink | M | → S-CP-002 | S-CP-002 | |
| 66-68 | ILoggerProvider eager-resolution deadlock explanation | D | explanatory; belongs in Why | — | |
| 71-73 | ILoggerProvider no direct dep on IHttpClientFactory/IPackageAccess; lazy IServiceProvider | K | `Build_FullMigrationAgentContainer_CompletesWithoutDeadlock` `tests/DevOpsMigrationPlatform.MigrationAgent.Tests/DiCompositionTests.cs:28` | R-AGT-OBS-006 | |
| 74-75 | DI composition test guards | M | becomes Checked by of R-AGT-OBS-006 | | |
| 76-77 | Program.cs wraps Build in 30 s timeout | C | `MigrationAgent/Program.cs:54` throws TimeoutException; confirm 30 s value | R-AGT-OBS-006 | only MigrationAgent; not Tfs agent |
| 80-81 | Known circular paths list | D | example, not rule | — | |
| 85-87 | Related links | — | not statements | — | |

### security-rules.md

| Line | Statement | V | Evidence | Target | Note |
|---|---|---|---|---|---|
| 7 | No secret literals | K | review / secret scan | R-ALL-009 | |
| 8 | Committed config uses `$ENV:VARNAME` for AccessToken | K | `EndpointAuthenticationOptionsTests.ResolvedAccessToken_HasJsonIgnoreAttribute` (tests/Abstractions.Tests) | R-ALL-009 | |
| 9 | No raw tokens on CLI args | K | review | R-ALL-009 | |
| 10 | Key Vault for hosted secrets | C | no hosted infra beyond test-env bicep | R-ALL-010 | phrase as "hosted secrets come from a secret store"; cloud infra is Q-CP-3 |
| 14 | Use IAzureDevOpsClientFactory; never `new VssConnection` | X | `new VssConnection` in `TfsProjectProcessProvider.cs:51`, `TfsProjectLifecycleProvider.cs:127` (factory itself `AzureDevOpsClientFactory.cs:88` is fine) | R-CNX-handoff | Work item: route TfsObjectModel lifecycle/process providers through a factory, or scope rule to AzureDevOpsServices connector (CNX area decides) |
| 15 | IOptions for credentials; no `Environment.GetEnvironmentVariable` in modules/connectors | K | rg in Modules = 0 | R-ALL-009 | |
| 16 | Document minimum PAT scopes | D | doc task, not a code rule | — | goes to guides |
| 20 | No tokens in logs | M | dup control-plane 110 | R-ALL-011 | |
| 21 | No customer values in App Insights; Customer scope | M | → R-ALL-012 | R-ALL-012 | |
| 22 | Safe error messages to API/CLI | K | review | R-ALL-011 | |
| 26 | Validate external input | C | too broad to check; narrow to config + API response deserialisation | R-ALL-013 | |
| 27 | Reject path traversal; `IArtefactStore` validates root | C | known drift IArtefactStore → IPackageAccess (brief); 16 files still reference IArtefactStore internally | R-PKG-handoff | PKG area owns |
| 31 | Source read-only creds for export | K | review / operator guide | R-ALL-014 | |
| 32 | CP never receives source/target credentials; they travel in encrypted payload | X | `Job.configPayload` carries raw scenario config (job-lifecycle.md:25); no encryption found on `POST /jobs` (`JobsController.cs:58`) | R-CP-004 + work item | Work item: verify/implement payload encryption or reword to "CP stores configPayload opaquely and never logs or reads credentials" (Q-CP-2) |

### data-sovereignty-rules.md

| Line | Statement | V | Evidence | Target | Note |
|---|---|---|---|---|---|
| 7 | Only agents write package | M | Constitution 2, ADR-0005 | R-CON-002 | |
| 8 | CP never caches package data | M | Constitution 3, ADR-0004 | R-CON-003 | |
| 12 | Customer data stays in package unless operator PackageUri | K | ADR-0005 | R-ALL-015 | |
| 13 | CP diagnostics stream may carry customer data | K | `DiagnosticsController.cs:39`; `ControlPlaneLoggerProvider` forwards all levels | R-CP-005 | contradicts data-classification-summary 18 — see Q-CP-4 |
| 17 | Customer values in logs use Customer scope | M | → R-ALL-012 | | |
| 18 | Work item IDs are system data | K | `DataClassification.cs:17` (System default) | lexicon "System data" | |
| 19 | App Insights exporters filter Customer | C | filter is logs only `DataClassificationLogProcessor.cs:30`; `OnEnd_CustomerClassifiedLog_IsFiltered` | R-ALL-012 | traces/metrics not filtered |
| 23 | Package operator-controlled in all modes | M | → R-ALL-015 | | |
| 24 | Hosted agents write to configured PackageUri | K | `Job.package.packageUri` | R-ALL-015 | |
| 30 | Reject `IArtefactStore.WriteAsync` from CLI/TUI/CP | C | rename to IPackageAccess; covered by R-CON-002 | R-CON-002 | |
| 31-32 | Reject copy to service storage; reject unclassified logging | M | → R-ALL-015, R-ALL-012 | | |
| 36 | "Rule 23" reference | D | brief: 23 rules is now 30; use bare IDs | — | |

### observability-transport-contract.md (ADR-0020) — the strongest file; code matches

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 10 | UnifiedWorkerEventWriter is the only agent→CP telemetry transport | K | `Infrastructure.Agent/Telemetry/UnifiedWorkerEventWriter.cs`; `Workers_DoNotInjectConcreteUnifiedWorkerEventWriter` | S-CP-001 |
| 11-12 | ControlPlaneLoggerProvider / TelemetryTimer enqueue through writer | K | `ControlPlaneTelemetryTimerTests` | S-CP-001 |
| 15-16 | WorkerEvent DTOs; WorkerEventsController sole ingestion | K | `WorkerEventsController.cs:63` | S-CP-001 |
| 17 | JobStreamController SSE `GET /jobs/{jobId}/stream?from=` | K | `JobStreamController.cs:51`; CLI `ControlPlaneClient.cs:227` | S-CP-002 |
| 19 | Removed types/endpoints must not reappear | K | `ControlPlaneProgressSink`, `ControlPlaneTelemetryClient` absent; route list has no `/agents/lease/{id}/(progress|complete|fail|...)` | S-CP-001 Forbidden |
| 23-40 | Wire schema, 7 kinds camelCase | K | `WorkerEventsController.cs:69` | S-CP-001 |
| 42-46 | Ack: route/body workerId match (400), lease resolve (404), `lastAcceptedSeq` | K | `WorkerEventsController.cs:69-83` | S-CP-001 |
| 51 | Progress dual-path CP + package | K | `PackageProgressSink` | S-CP-001 |
| 52-53 | Diagnostics/tasks/metrics routing | M | → S-CP-001 surface | |
| 54 | Terminal flushed immediately | K | `UnifiedWorkerEventWriter.cs:107,145`; `AgentWorkerBase.cs:257` | S-CP-001/G3 |
| 55 | Batch ≤50 / 500 ms, unbounded channel | K | `UnifiedWorkerEventWriter.cs:38-39` | S-CP-001/G4 |
| 56 | Ack'd delivery, 5 attempts exp backoff, 429 → 2 s | C | `UnifiedWorkerEventWriter.cs:40,192-235`: after 5 failures batch is dropped with a log (line 235) — "No silent loss" should read "no unlogged loss" | S-CP-001/G5 |
| 57 | Only other agent calls: lease GET, heartbeat POST | K | `AgentLeaseController.cs:42`, `ProgressController.cs:42` | S-CP-003 |
| 58 | Append-only stores, 50,000 caps | K | `JobProgressOptions.cs:17`, `DiagnosticLogStoreOptions.cs:27` | S-CP-002/G2 |
| 59 | Stream replay, 15 s heartbeat, job-ended/failed; CLI polls bootstrap | C | `TelemetryController.cs:78` bootstrap; CLI also polls `/telemetry` (`TelemetryPoller.cs:59`) and `/progress` (`ControlPlaneClient.cs:118`) | S-CP-002 |
| 60 | Must preserve O-1..O-5 | M | cross-ref only → See | |

### lease-coordination-contract.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 7-12 | Surface types | K | `AgentWorkerBase.cs` | S-CP-003 |
| 16 | Worker polls lease endpoint and dispatches | K | `AgentWorkerBase.cs:110-154` | S-CP-003 |
| 17 | Lease/package state set before dispatch, cleared after | K | `AgentWorkerBaseLeaseCoordinationTests.ExecuteAsync_WhenJobDispatchThrows_ClearsActiveLeaseAndPackageState` | S-CP-003/G2 |
| 18 | Terminal via unified channel, not /complete /fail | M | → S-CP-001/G3 | |
| 19 | 15 s heartbeat parallel to execution | M | `AgentWorkerBase.cs:222` → S-CP-003/G3 | |

### telemetry-model.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 11-15 | Three channels: ProgressEvent, JobMetrics, OTel | K | CP architecture prose | CP architecture |
| 17 | Bootstrap carries snapshot + seq for resubscribe | K | `TelemetryController.cs:78` | S-CP-002 |
| 21-24 | CLI uses `/progress?follow=true` + `/telemetry` | C | follow path superseded by `/stream` (`ControlPlaneClient.cs:227`); `/telemetry` still polled | S-CP-002 |
| 26 | OTel metrics never feed CLI | C | reword as guarantee | S-CP-002/G4 |
| 30-32 | Data flow; "CP buffers events" | C | stores are append-only, not buffers (`JobProgressStore.cs:74`) | CP architecture |
| 36 | ProgressEvent.Metrics not authoritative for net10 | M | → R-AGT-OBS-004 | |
| 37 | High-card data in traces/logs, not metric dims | M | → R-ALL-012 | |
| 38 | Changes must fit three-channel model | D | process rule → speckit | |
| 42 | Metric names `platform.<domain>.<phase>.<measure>`; old prefixes obsolete | C | `WellKnownControlPlaneMetricNames.cs:13`; span name `discovery.dependencies` still exists (span, not metric — fine) | R-ALL-016 |
| 46 | Telemetry types live in abstractions | D | generic; covered by architecture rules | |
| 50-59 | Project lifecycle visibility fields | D | connector-specific; hand to CNX reconcile | |

### control-plane-concept.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 3 | Coordinates, never executes | M | R-CON-003 | |
| 7 | Job admission validates and creates record | C | `JobsController.cs:58`; validation is CLI-side (job-lifecycle 29) | CP README "Does" |
| 8 | Exclusive lease per job | K | `ILeaseJobResolver` | S-CP-003/G1 |
| 9 | Heartbeats renew lease | C | heartbeat only records liveness (`ProgressController.cs:46`, `ILeaseJobResolver.cs:35`); no expiry/renewal | S-CP-003/G3 |
| 10-12 | Stores telemetry, progress, diagnostics | K | Telemetry/Progress/Diagnostics controllers | CP README |
| 11 | "proxies SSE from agents" | D | CP stores and replays; agents do not stream SSE | |
| 13 | Entitlement enforcement at admission and renewal | X | `entitlement` absent in `src/DevOpsMigrationPlatform.ControlPlane` | backlog | see entitlements file |
| 17-18 | No phase execution, no package writes | M | R-CON-003, R-CON-002 | |
| 19 | No credentials | M | → R-CP-004 | |
| 20 | Package checkpoint is authoritative progress | K | Constitution 5 | R-CP-003 |
| 24-29 | Agent lifecycle endpoints `/jobs/available`, `POST /jobs/{id}/lease`, `PUT .../heartbeat` 30 s, `/progress`, `/telemetry`, `/complete`, `/fail` | D | **ADR-0020 drift**: none exist; real = `GET /agents/lease`, `POST /agents/lease/{leaseId}/heartbeat` 15 s, `POST /workers/{workerId}/events` | replaced by S-CP-001, S-CP-003 |
| 35-37 | API channel table | D | superseded by S-CP-002 surface table | |

### job-lifecycle.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 13 | `Abstractions.Jobs.Job` is the dispatch token | K | lexicon | lexicon "Job" |
| 15-23 | Job shape fields | D | duplicates code; point to type | |
| 25 | configPayload materialised by agent | K | | S-CP-003 note |
| 29-34 | 6-step lifecycle | D | prose → CP architecture "How it flows" | |
| 34 | Terminal states Completed/Failed/Cancelled, pause/resume | C | verify `JobStatus` enum; pause not found on controllers | CP architecture |
| 38-40 | Responsibilities | M | R-CON-002/003, CLI rules | |
| 44 | packageUri is a URI | K | | R-CP-008 |
| 45 | Job identity/visibility server-side | M | → R-CP-002 (pending) | |
| 46 | Resume Auto default; ForceFresh resets cursors | M | PKG/AGT resume rule | R-CON-005 |
| 47 | Run folders audit, not resume | M | S-PKG-001/G2 | |
| 51-56 | Split-phase; import auto-runs prepare | K→handoff | AGT area | |

### entitlements-model.md

All 11 statements: **D (drop)**, except line 3 (modules never check entitlements) **C → R-MOD handoff**.
Evidence: no entitlement, licence, usage-delta, snapshot, `LeaseExpired` or lease-expiry code in `src/` (rg "entitle" in ControlPlane = 0; only hit is unrelated `AzureDevOpsTeamTarget.cs`; `LeaseExpired` = 0; `ILeaseJobResolver.cs:27` mentions expiry only in a comment). `PUT /jobs/{id}/heartbeat` does not exist. This file describes an unbuilt feature; per Q10 it becomes a backlog item, not spec. Lease-expiry/reclaim (lines 31-34) is a real gap worth a work item (see Q-CP-1).

### data-classification-summary.md

| Line | Statement | V | Evidence | Target |
|---|---|---|---|---|
| 7-11 | Customer/System/Derived table | K | `DataClassification.cs` enum (System=0, Customer, Derived) | lexicon |
| 15 | WI IDs are System | M | → lexicon | |
| 16 | `DataClassification.Customer(value)` scope | C | no such method; API is `DataClassificationScope.Begin(DataClassification.Customer)` or `logger.BeginDataScope(...)` (`DataClassificationExtensions.cs:22`) | R-ALL-012 |
| 17 | Span tags with Customer data not to App Insights | M | → R-ALL-012 | |
| 18 | CP must not receive Customer data in telemetry exports | M | conflicts with data-sovereignty 13 → Q-CP-4 | R-CP-005 |
| 23-24 | Code sample | D-ish (fix) | sample uses non-existent API | guide |

## 3. Proposed entries

### docs/specs/control-plane/contracts.md

```markdown
### S-CP-001: Worker event channel

The one transport for every agent-to-control-plane telemetry and terminal signal.

- **Owner:** system:control-plane, `src/DevOpsMigrationPlatform.ControlPlane/Controllers/WorkerEventsController.cs`
- **Consumers:** system:agent (`UnifiedWorkerEventWriter`, `ControlPlaneLoggerProvider`, `ControlPlaneTelemetryTimer`, `AgentWorkerBase`)
- **Kind:** http
- **Surface:**

  | Verb | Route | Request | Response |
  |---|---|---|---|
  | POST | `/workers/{workerId}/events` | `WorkerEventBatch { workerId, leaseId, events[WorkerEvent{seq, timestamp, kind, payloadJson}] }` | `200 WorkerEventAck { lastAcceptedSeq }`, `400` workerId mismatch, `404` unknown lease |

- **Guarantees:**
  1. `kind` is one of heartbeat, progress, diagnostic, metrics, snapshot, tasks, terminal (camelCase `WorkerEventKind`).
  2. The control plane rejects a batch whose route `workerId` differs from the body, and resolves the job only through the lease.
  3. A terminal event is flushed immediately, bypassing the batch timer.
  4. A batch closes at 50 events or 500 ms, whichever comes first.
  5. Delivery is acknowledged; a failed batch retries up to 5 times with exponential backoff, waits 2 s on HTTP 429, and is logged when finally dropped.
- **Forbidden:** per-lease telemetry routes under `/agents/lease/{leaseId}/` other than heartbeat; `ControlPlaneProgressSink`; `ControlPlaneTelemetryClient`; any HTTP path in `ControlPlaneLoggerProvider`.
- **Checked by:** `test:AbstractionsPortArchitectureTests.Workers_DoNotInjectConcreteUnifiedWorkerEventWriter`, `test:AbstractionsPortContractTests.CoreAgentServices_ResolveWorkerEventWriterPort_ToTheSingletonChannel`; backlog: route-inventory test asserting no forbidden routes, and a writer test for G3-G5
- **Source:** ADR-0020
```

```markdown
### S-CP-002: Job read stream

The one way the CLI and TUI read job progress, diagnostics, task lists and counters.

- **Owner:** system:control-plane, `src/DevOpsMigrationPlatform.ControlPlane/Controllers/JobStreamController.cs`
- **Consumers:** system:cli
- **Kind:** http
- **Surface:**

  | Verb | Route | Request | Response |
  |---|---|---|---|
  | GET | `/jobs/{jobId}/stream?from={seq}` | — | SSE: progress + diagnostics replayed from `seq`, then live |
  | GET | `/jobs/{jobId}/bootstrap` | — | latest snapshot, task list and resume `seq` |
  | GET | `/jobs/{jobId}/telemetry` | — | aggregate `JobMetrics` |
  | GET | `/jobs/{jobId}/progress`, `/diagnostics`, `/snapshot`, `/tasks` | — | point-in-time reads |

- **Guarantees:**
  1. The stream sends a heartbeat comment every 15 s and ends with `event: job-ended` or `event: job-failed`.
  2. Job progress and diagnostic stores are append-only per job and stop accepting at `MaxEventsPerJob` / `MaxRecordsPerJob` (default 50,000) with a warning.
  3. Counters shown by the CLI come from `/telemetry` or `/bootstrap`, never from OTel metrics or an in-process sink.
- **Forbidden:** CLI or TUI reading progress from an in-process `IProgressSink`.
- **Checked by:** review; backlog: JobStream replay/termination test
- **Source:** ADR-0020
```

```markdown
### S-CP-003: Lease

How an agent obtains a job and proves it is alive.

- **Owner:** system:control-plane, `src/DevOpsMigrationPlatform.ControlPlane/Controllers/AgentLeaseController.cs`
- **Consumers:** system:agent (`AgentWorkerBase`, `JobAgentWorker`, `TfsJobAgentWorker`)
- **Kind:** http
- **Surface:**

  | Verb | Route | Request | Response |
  |---|---|---|---|
  | GET | `/agents/lease?capabilities={ConnectorType,...}` | long-poll | lease id + `Job` |
  | POST | `/agents/lease/{leaseId}/heartbeat` | — | `204`, `404` unknown lease |

- **Guarantees:**
  1. A job is leased to one agent at a time, and only to an agent whose capabilities cover every connector in the job.
  2. Active lease and package state are set before dispatch and cleared after completion or failure.
  3. The agent sends a heartbeat every 15 s in parallel with execution; the control plane records it as liveness only.
- **Forbidden:** job-completion or failure signalled outside S-CP-001.
- **Checked by:** `test:AgentWorkerBaseLeaseCoordinationTests.ExecuteAsync_WhenJobDispatchThrows_ClearsActiveLeaseAndPackageState`
- **Source:** ADR-0020, ADR-0004
```

### docs/specs/control-plane/rules.md

```markdown
### R-CP-003: Package checkpoints, not the control plane, decide resume

The control plane's job and progress records are for display; resume reads cursors from the package.

- **Why:** the package is the source of truth and must resume without the control plane.
- **Applies to:** system:control-plane
- **Checked by:** review
- **Source:** ADR-0003, ADR-0004
- **See:** R-CON-005

### R-CP-004: The control plane never reads or logs connector credentials

The control plane stores a job's `configPayload` opaquely and never deserialises, logs or exposes the credentials inside it.

- **Why:** credentials belong to the agent that uses them.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlane/**`, `src/DevOpsMigrationPlatform.ControlPlaneHost/**`
- **Checked by:** review (backlog: architecture test that ControlPlane does not reference connector option types)
- **Source:** ADR-0004
- **See:** R-ALL-009

### R-CP-005: The diagnostics stream is customer-data bearing

Diagnostic records stored and served by the control plane may contain customer data and are treated as such.

- **Why:** agents forward classified logs to the control plane for operators.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlane/Controllers/DiagnosticsController.cs`, `src/DevOpsMigrationPlatform.ControlPlane/Jobs/DiagnosticLogStore.cs`
- **Checked by:** review
- **Source:** ADR-0005
- **See:** R-ALL-012

### R-CP-007: One control plane instance per deployment

A deployment runs a single control plane instance, because job, lease and progress stores are in memory.

- **Why:** a second instance would split leases and lose events.
- **Applies to:** system:control-plane, system:platform
- **Checked by:** review
- **Source:** ADR-0004

### R-CP-008: A job addresses its package by URI

`Job.package.packageUri` is a URI, never a raw filesystem path.

- **Why:** the same job must run against filesystem and blob packages.
- **Applies to:** system:control-plane, system:cli
- **Checked by:** review
- **Source:** ADR-0005
```

(R-CP-001 "coordinates, never executes" and R-CP-002 "never caches package data" are constitution items R-CON-003 / R-CON-002; reserved IDs not reused.)

### docs/specs/platform/rules.md

```markdown
### R-PLT-001: One AppHost and one ServiceDefaults

The solution has exactly one Aspire AppHost and one ServiceDefaults project, and ServiceDefaults holds no domain logic.

- **Why:** one composition root for development and observability defaults.
- **Applies to:** `src/DevOpsMigrationPlatform.AppHost/**`, `src/DevOpsMigrationPlatform.ServiceDefaults/**`
- **Checked by:** review
- **Source:** ADR-0017

### R-PLT-002: The TFS agent stays outside the .NET 10 graph

No .NET 10 project references `DevOpsMigrationPlatform.TfsMigrationAgent`, and neither the CLI nor the TFS agent is an AppHost resource.

- **Why:** net481 cannot load into net10 processes and is spawned only by `AgentLifecycleService`.
- **Applies to:** `src/**/*.csproj`, `src/DevOpsMigrationPlatform.AppHost/**`
- **Checked by:** review (backlog: build check on ProjectReference)
- **Source:** ADR-0013

### R-PLT-003: Processes start only through the canonical launchers

The CLI starts the control plane through `LocalStackHost` or `ChildProcessHost`, `AgentLifecycleService` starts agents, and the AppHost is used only for development.

- **Why:** one launch path per topology keeps standalone runs free of Aspire.
- **Applies to:** system:cli, system:control-plane, system:platform
- **Checked by:** review
- **Source:** ADR-0017

### R-PLT-004: .NET 10 hosts use ServiceDefaults

Every .NET 10 host calls `builder.AddServiceDefaults(<service name>)` and gets health, OTel and resilience only from it.

- **Why:** one observability and health configuration for every service.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/Program.cs`, `src/DevOpsMigrationPlatform.ControlPlaneHost/Program.cs`
- **Checked by:** review
- **Forbidden:** custom `/health` or metrics endpoints outside ServiceDefaults.

### R-PLT-005: Agents read the control plane address from configuration

Agents take the control plane base URL from `ControlPlane:BaseUrl`, with one shared default for standalone.

- **Why:** the same agent binary runs standalone, under Aspire and hosted.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/**`, `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** review
```

### docs/specs/agent/rules.md (observability)

```markdown
### R-AGT-OBS-001: Every module operation has a span

Each module operation starts an `ActivitySource` span named `{operation}.{subject}` and tagged `module`.

- **Why:** traces are the deep-diagnosis channel.
- **Applies to:** system:modules, system:agent
- **Checked by:** review

### R-AGT-OBS-002: Module operations record metrics through IPlatformMetrics

Module operations record attempt, completion, error, duration and in-flight through `IPlatformMetrics` methods.

- **Why:** aggregate counters feed dashboards and the CLI progress view.
- **Applies to:** system:modules
- **Checked by:** review

### R-AGT-OBS-003: An enabled module that does nothing says so

Module operations log Information at start and completion, Warning on skips, partial failure or zero-count completion when enabled, and Error with the exception on failure.

- **Why:** a silent zero-count run is indistinguishable from a fake implementation.
- **Applies to:** system:modules
- **Checked by:** review

### R-AGT-OBS-004: Item-producing operations emit progress

They emit a `ProgressEvent` through an optional `IProgressSink?` at start, per item or per batch of at most 50, and at completion; .NET 10 agents leave `ProgressEvent.Metrics` null.

- **Why:** progress is the narrative channel the CLI streams.
- **Applies to:** system:modules
- **Checked by:** review
- **See:** S-CP-001

### R-AGT-OBS-005: Fetch and discovery report progress as a bare count

Callers of `IWorkItemFetchService.FetchAsync` and `IWorkItemDiscoveryService` pass a non-null `IProgress<int>` wired to their sink; infrastructure never takes `IProgressSink`.

- **Why:** long fetches must show movement without coupling infrastructure to the event model.
- **Applies to:** system:modules, system:connectors
- **Checked by:** review
- Allowed nulls: `InventoryService`, `CatalogService`, `TfsJobAgentWorker`, tests.

### R-AGT-OBS-006: Logger providers resolve dependencies lazily

An `ILoggerProvider` takes `IServiceProvider` and resolves `IHttpClientFactory`, `IPackageAccess` or any logger-dependent service on first use.

- **Why:** eager resolution during `Host.Build()` deadlocks silently.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Telemetry/**`
- **Checked by:** `test:DiCompositionTests.Build_FullMigrationAgentContainer_CompletesWithoutDeadlock`
```

### docs/specs/rules.md (cross-system)

```markdown
### R-ALL-009: Credentials come from environment or options, never from source or arguments

Tokens reach code only through `IOptions<T>` bound from `$ENV:VARNAME` references; they never appear as literals, in committed config, or as CLI arguments.

- **Why:** a committed or echoed token is a leaked token.
- **Applies to:** all
- **Checked by:** `test:EndpointAuthenticationOptionsTests.Serialize_DoesNotIncludeResolvedAccessToken`, review

### R-ALL-010: Hosted secrets come from a secret store

Hosted deployments read secrets from a managed secret store; local runs use User Secrets.

- **Why:** appsettings files are committed.
- **Applies to:** system:platform
- **Checked by:** review

### R-ALL-011: Logs and errors carry no secrets

Tokens and passwords are never logged, and errors returned to the API or CLI omit internal paths, connection strings and tokens; no service writes to the console instead of the logger.

- **Why:** logs and errors leave the process.
- **Applies to:** all
- **Checked by:** review

### R-ALL-012: Customer data is classified before it is logged

Code that logs field values, project names, org URLs, display names or attachment paths does so inside `DataClassificationScope.Begin(DataClassification.Customer)`, and exported metric dimensions are low-cardinality system values.

- **Why:** the export filter drops Customer-scoped logs before Azure Monitor.
- **Applies to:** all
- **Checked by:** `test:DataClassificationLogProcessorTests.OnEnd_CustomerClassifiedLog_IsFiltered`, review

### R-ALL-014: Export uses read-only source credentials

Export needs only read access to the source; write credentials are used only for the import target.

- **Why:** least privilege on the customer's source.
- **Applies to:** system:connectors
- **Checked by:** review

### R-ALL-015: Customer data stays in the operator's package

Customer data is written only to the package at the job's `packageUri`, which the operator controls.

- **Why:** data sovereignty.
- **Applies to:** all
- **Checked by:** review
- **Source:** ADR-0005

### R-ALL-016: Metric names follow platform.<domain>.<phase>.<measure>

- **Why:** one queryable namespace.
- **Applies to:** all
- **Checked by:** review (backlog: test over `WellKnown*MetricNames`)
```

R-ALL-013 (input validation) left as an open question: too broad to check as written.

### Lexicon terms (docs/specs/lexicon.md)

```markdown
- **Customer data:** field values, project names, org URLs, display names, attachment paths.
  - **In code:** `DataClassification.Customer`, `DataClassificationScope`
- **System data:** IDs (work item, job), module and metric names; safe for external telemetry.
  - **In code:** `DataClassification.System`
- **Derived data:** counts, durations, rates. **In code:** `DataClassification.Derived`
- **Job:** the dispatch token from CLI to agent. **In code:** `DevOpsMigrationPlatform.Abstractions.Jobs.Job`
- **Lease:** one agent's exclusive claim on a job. **Not:** reservation. **In code:** `ILeaseJobResolver`, `ActiveLeaseState`
- **Worker event:** one item on S-CP-001. **Not:** per-lease telemetry. **In code:** `WorkerEvent`, `WorkerEventKind`
```

## 4. Merge clusters and open questions

### Merge clusters
- **No package writes / no caching by CP** (data-sovereignty 7-8, 30; control-plane-concept 17-18; job-lifecycle 39; control-plane-rules 112) → R-CON-002, R-CON-003.
- **Customer data classification** (observability 12-13, security 9, data-sovereignty 5/7, data-classification 16-17, telemetry-model 37) → R-ALL-012.
- **Secrets** (security 1-4,6; control-plane-rules 76-77, 96, 109) → R-ALL-009/010.
- **TFS outside net10/AppHost** (control-plane-rules 16,19,23,92,96,102-104) → R-PLT-002.
- **Agent-to-CP transport** (transport contract, lease contract 18-19, control-plane-rules 94, control-plane-concept 24-29) → S-CP-001 / S-CP-003.
- **CLI read path** (observability 62, telemetry-model 21-26, transport 59) → S-CP-002.

### ADR-0020 drift found
- `control-plane-concept.md:24-37` and `entitlements-model.md:9` describe `GET /jobs/available`, `POST /jobs/{id}/lease`, `PUT /jobs/{id}/heartbeat` (30 s), `POST /jobs/{id}/progress|telemetry|complete|fail` — none exist. Real routes: `AgentLeaseController.cs:42`, `ProgressController.cs:42`, `WorkerEventsController.cs:63`.
- `telemetry-model.md:23` still names `progress?follow=true` as the CLI path; CLI uses `/stream` (`ControlPlaneClient.cs:227`).
- Code comments still say `capabilities=tfs` (`TfsJobAgentWorker.cs:48`, `TfsMigrationAgentServiceExtensions.cs:88`); code uses `ConnectorType.TeamFoundationServer` (line 97).

### Change-the-code work items
1. Hardcoded `http://localhost:5100` fallbacks in both agents (`MigrationAgent/Program.cs:34`, `TfsMigrationAgent/Program.cs:82`, `AgentOtelExtensions.cs:44`) → one shared constant.
2. `new VssConnection` outside the factory in `TfsProjectProcessProvider.cs:51`, `TfsProjectLifecycleProvider.cs:127`.
3. Credential handling on `POST /jobs`: claimed "encrypted payload" not found.
4. Cloud deployment (azd, Container Apps, KEDA, `ContainerAgentLauncher`) not built.
5. Entitlement enforcement not built.
6. Lease expiry/reclaim not built (heartbeat recorded, never acted on).
7. Route-inventory test for S-CP-001 Forbidden list; JobStream test for S-CP-002.

### Open questions for Martin
- **Q-CP-1:** Lease expiry and reclaim: wanted now (work item) or drop the claim? Today a dead agent's job is never re-leased.
- **Q-CP-2:** Is `configPayload` meant to be encrypted end to end? If not, accept R-CP-004 wording (opaque, never read/logged).
- **Q-CP-3:** Cloud topology (azd/Container Apps/KEDA/Key Vault/`ContainerAgentLauncher`): backlog or drop from spec?
- **Q-CP-4:** Conflict: data-sovereignty says the CP diagnostics stream may carry customer data; data-classification-summary says the CP must not receive customer data. Code forwards all logs to CP. Proposed: keep R-CP-005, drop the other.
- **Q-CP-5:** The classification filter covers logs only; trace span tags and metrics are not filtered. Is "never to App Insights" for traces a code work item?
- **Q-CP-6:** Entitlements model is wholly unbuilt: drop to backlog (proposed) or keep as product decision?
- **Q-CP-7:** `control-plane-rules.md` is mostly platform/hosting; confirm its content goes to `platform/rules.md` rather than `control-plane/`.
