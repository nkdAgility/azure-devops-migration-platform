---
kind: readme
system: control-plane
prefix: CP
---

# Control plane

## Is

The coordination service between the CLI and the agents. It queues jobs, leases each job to one
agent, and stores the progress, diagnostics, task lists and counters that agents send, so the CLI
and TUI can read them. It never runs migration logic and never touches the package.

## Does

- Accepts jobs from the CLI and keeps their state: Queued, Leased, Running, Completed or Failed.
- Leases a job to an agent whose connectors cover the job, and records the agent's heartbeat.
- Ingests every agent signal through one channel: `POST /workers/{workerId}/events`.
- Keeps append-only, capped per-job stores of progress, diagnostics, tasks, snapshots and metrics.
- Serves those stores to the CLI and TUI as point reads and as one replayable stream.
- Starts local agents through `AgentLifecycleService` in the control plane host.

## Owns seams

- S-CP-001: Worker event channel
- S-CP-002: Job read stream
- S-CP-003: Lease
- S-CP-004: Job submission

## Consumes

- Nothing from other systems at runtime. Agents and the CLI call its seams; it calls none of theirs.

## Read next

- `rules.md` for the control plane rules; `../rules.md` for the cross-system security and telemetry rules.
- `contracts.md` for the full seam entries.
- `behaviour.md` for proven control plane behaviour.
- ADR-0004, ADR-0005, ADR-0006, ADR-0008, ADR-0020.
