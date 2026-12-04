---
kind: architecture
system: cli
prefix: CLI
---

# CLI architecture

## Parts

| Part | Where | What it does |
| --- | --- | --- |
| Commands | `src/DevOpsMigrationPlatform.CLI.Migration/Commands/` | Spectre.Console.Cli commands: `queue`, `prepare`, `manage`, `tui`, `discovery`, `config`, `controlplane start`, `agent start` |
| `QueueCommand` | `src/DevOpsMigrationPlatform.CLI.Migration/Commands/` | Validates the config against the generated schema and submits a job |
| `TuiCommand` and views | `src/DevOpsMigrationPlatform.CLI.Migration/Views/` | Terminal.Gui dashboard over every visible job |
| Job runners | `src/DevOpsMigrationPlatform.CLI.Migration/JobRunners/` | Submit a job and follow it, choosing the view by job kind |
| `EnvironmentVariableResolver` | `src/DevOpsMigrationPlatform.CLI.Migration/Options/` | Resolves environment references in operator settings |

## How it flows

```mermaid
flowchart LR
  Op[Operator] --> Cmd[Command]
  Cmd -- validate config --> Schema[migration.schema.json]
  Cmd -- submit job --> CP[Control plane]
  CP -- job stream + metrics --> View[Progress view / TUI]
  View --> Op
```

The operator runs a command; `queue` validates the config against the generated schema and submits a job whose kind comes from the config.
Without `--url`, the CLI starts a local control plane and agent; with `--url`, it talks to that control plane.
With `--follow`, the CLI reads the job's unified stream and shows progress, diagnostics and counters, with the view picked by job kind.
Counters come from the control plane's job metrics, and every module counter has a progress row.
`manage` lists, inspects, pauses, resumes and cancels jobs, and logs in and out of a control plane.
`tui` opens a dashboard over every visible job, built on the same stream.
When a job fails, the CLI exits non-zero and points the operator at `.migration/errors.json` in the package.
The CLI submits and observes; agents do the migrating.

## Constraints

- R-CON-002: Only migration agents write the package
- R-ALL-011: Every run goes CLI to control plane to agent
- R-CLI-001: Live job data comes from the unified job stream
- R-CLI-002: Counters come from control-plane job metrics
- R-CLI-003: The CLI wires no in-process progress sink
- R-CLI-004: The CLI submits and observes; it does not migrate
- R-CLI-005: Commands hold no business logic
- R-CLI-007: Queue validates config before it submits
- R-CLI-010: Job kind selects the view
- R-CLI-011: Error pointers name the package errors file
- R-CLI-013: Spectre.Console.Cli and Terminal.Gui only
- S-CP-002: Job read stream
- S-CP-004: Job submission
- S-PKG-002: Package layout

## Decisions

- ADR-0004: Control Plane Does Not Execute Migrations
- ADR-0005: Agent-Only Package Write Access
- ADR-0007: Compiler-Enforced Project Boundary Topology
- ADR-0015: Mode-Driven CLI and TUI UI Contract
- ADR-0020: Unified Worker-Event Channel
