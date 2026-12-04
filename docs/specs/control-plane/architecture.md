---
kind: architecture
system: control-plane
prefix: CP
---

# Control plane architecture

## Parts

| Part | Where | What it does |
| --- | --- | --- |
| `JobsController` | `src/DevOpsMigrationPlatform.ControlPlane/Controllers/` | Accepts job submissions and job management calls |
| `AgentLeaseController` | `src/DevOpsMigrationPlatform.ControlPlane/Controllers/` | Leases a queued job to an agent whose connectors cover it, and takes heartbeats |
| `WorkerEventsController` | `src/DevOpsMigrationPlatform.ControlPlane/Controllers/` | Ingests every agent signal at `POST /workers/{workerId}/events` |
| `JobStreamController` | `src/DevOpsMigrationPlatform.ControlPlane/Controllers/` | Serves one replayable stream of a job's events to the CLI and TUI |
| `ProgressController`, `DiagnosticsController`, `TelemetryController` | `src/DevOpsMigrationPlatform.ControlPlane/Controllers/` | Point reads of progress, diagnostics and job metrics |
| `JobStore`, `JobProgressStore`, `DiagnosticLogStore`, `InMemoryJobTaskStore`, `JobSnapshotStore`, `JobMetricsStore` | `src/DevOpsMigrationPlatform.ControlPlane/Jobs/` | Append-only, capped per-job stores |
| `AgentLifecycleService` | `src/DevOpsMigrationPlatform.ControlPlaneHost/AgentLifecycle/` | Starts local agents from the control plane host |

## How it flows

```mermaid
sequenceDiagram
  participant CLI as CLI / TUI
  participant CP as Control plane
  participant AG as Agent
  CLI->>CP: submit job (kind + config payload)
  AG->>CP: lease request with connector coverage
  CP-->>AG: job and config payload
  AG->>CP: worker events (tasks, progress, diagnostics, metrics)
  CLI->>CP: follow job stream / point reads
  CP-->>CLI: replayed and live events
```

The CLI submits a `Job` with a kind and a config payload, and the job enters the Queued state.
An agent asks for a lease, and the control plane hands over a job whose connectors the agent covers, moving it to Leased.
The config payload travels to the agent as opaque text.
As the job runs, the agent posts task lists, progress, diagnostics, snapshots and counters as worker events on one channel.
Each signal lands in its own capped, append-only per-job store, and the job moves through Running to Completed or Failed.
The CLI and TUI read those stores as one replayable stream or as point reads; the three views are progress, metrics and diagnostics.
Resume decisions come from cursors in the package, not from control plane records.
The control plane host starts the TFS agent once, as a separate process, through `AgentLifecycleService`.

## Constraints

- R-CON-003: The control plane coordinates and never executes
- R-CON-009: Agent telemetry uses the unified worker-event channel
- R-CP-001: The control plane references no connector or agent project
- R-CP-002: Package cursors, not control plane records, decide resume
- R-CP-003: The control plane routes the config payload opaquely
- R-CP-004: The diagnostics stream carries customer data
- R-CP-005: One control plane instance per deployment
- R-CP-006: Job and lease state change only through their stores
- R-CP-007: The control plane host spawns the TFS agent once, as a process
- R-ALL-011: Every run goes CLI to control plane to agent
- S-CP-001: Worker event channel
- S-CP-002: Job read stream
- S-CP-003: Lease
- S-CP-004: Job submission

## Decisions

- ADR-0004: Control Plane Does Not Execute Migrations
- ADR-0005: Agent-Only Package Write Access
- ADR-0006: Three-Channel Observability
- ADR-0008: Configuration Travels in the Package
- ADR-0009: Single Job Class with Kind Discriminator
- ADR-0020: Unified Worker-Event Channel
