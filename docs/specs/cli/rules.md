---
kind: rules
system: cli
prefix: CLI
---

# CLI rules

### R-CLI-001: Live job data comes from the unified job stream

The CLI and TUI follow a job only through `GET /jobs/{jobId}/stream?from={seq}`, resuming from the last sequence number they saw.

- **Why:** one stream gives ordered, resumable progress, diagnostics and status.
- **Applies to:** system:cli
- **Checked by:** review
- **Forbidden:** following a job through the retired per-signal follow endpoints (`/progress?follow=true`, `/diagnostics?follow=true`).
- **Source:** ADR-0020
- **See:** R-CON-009, S-CP-002

### R-CLI-002: Counters come from control-plane job metrics

Counter values in CLI and TUI views come from the `JobMetrics` the control plane serves with the job bootstrap or telemetry read, never from `ProgressEvent.Metrics`.

- **Why:** `ProgressEvent.Metrics` is empty for .NET 10 agents, so reading it shows silent zeros.
- **Applies to:** system:cli
- **Checked by:** review
- **Forbidden:** `ProgressEvent.Metrics` as a counter source.
- **Source:** ADR-0020

### R-CLI-003: The CLI wires no in-process progress sink

CLI and TUI code receives progress only from the control plane and registers no `IProgressSink`.

- **Why:** an in-process sink bypasses the control plane and shows data no other client sees.
- **Applies to:** system:cli
- **Checked by:** review
- **Source:** ADR-0004, ADR-0007, ADR-0020

### R-CLI-004: The CLI submits and observes; it does not migrate

Migration commands submit jobs and read their state through the control plane; the CLI holds no package write path and references only Abstractions, Infrastructure and ServiceDefaults, never an agent host, control-plane or connector project.

- **Why:** keeps Source, Files, Target intact and package writes with agents only.
- **Applies to:** system:cli
- **Checked by:** review
- **Source:** ADR-0004, ADR-0005, ADR-0007
- **See:** R-CON-001, R-CON-002, R-CON-003

### R-CLI-005: Commands hold no business logic

`Command` classes parse settings, call services and render results; logic lives in services they resolve.

- **Why:** command code stays thin, so behaviour is testable without the console.
- **Applies to:** `src/DevOpsMigrationPlatform.CLI.Migration/Commands/**`
- **Checked by:** review
- **See:** R-CON-006

### R-CLI-006: Commands match the command reference

Every registered command, branch and option appears in `docs/cli-guide.md` with the behaviour it has, and its `--help` description matches that behaviour.

- **Why:** operators run what the guide and help say.
- **Applies to:** `src/DevOpsMigrationPlatform.CLI.Migration/Program.cs`, `src/DevOpsMigrationPlatform.CLI.Migration/Settings/**`
- **Checked by:** review

### R-CLI-007: Queue validates config before it submits

`queue` validates the config against the generated schema and submits no job when validation reports an error.

- **Why:** a broken config fails at the operator's terminal, not on an agent.
- **Applies to:** `src/DevOpsMigrationPlatform.CLI.Migration/Commands/QueueCommand.cs`
- **Checked by:** `test:SchemaValidationObservabilityTests.Validate_WithUnknownKey_LogsErrorWithJsonPathAndConstraint`
- **Source:** ADR-0021
- **See:** B-PLT-006

### R-CLI-008: Every module counter has a progress row

Each counter group in `MigrationCounters` has a rendered row in `QueueCommand.BuildProgressRenderable`, with work items first, then identities, nodes and teams.

- **Why:** a counter with no row is invisible to the operator.
- **Applies to:** `src/DevOpsMigrationPlatform.CLI.Migration/Commands/QueueCommand.cs`
- **Checked by:** review

### R-CLI-009: Failing commands exit non-zero

A command that fails returns a non-zero exit code.

- **Why:** scripts and CI depend on the exit code.
- **Applies to:** system:cli
- **Checked by:** `test:DiscoveryInventoryTests.DiscoveryInventory_InvalidPat_ExitsWithNonZeroCodeAndErrorMessage`

### R-CLI-010: Job kind selects the view

`queue --follow`, `manage status` and `tui` choose their view from the job `Kind` as `docs/ui-mode-contract.md` defines it, and a change to that rendering updates the contract and its tests together.

- **Why:** `queue` is a submission command, so the command name cannot choose a view.
- **Applies to:** `src/DevOpsMigrationPlatform.CLI.Migration/Commands/**`, `src/DevOpsMigrationPlatform.CLI.Migration/Views/**`
- **Checked by:** review
- **Source:** ADR-0015

### R-CLI-011: Error pointers name the package errors file

When a job fails or is blocked, the CLI points the operator at `.migration/errors.json` under the package root, the file the agent writes.

- **Why:** an operator sent to the wrong file cannot diagnose the failure.
- **Applies to:** `src/DevOpsMigrationPlatform.CLI.Migration/Commands/**`
- **Checked by:** review
- **See:** S-PKG-002, R-PKG-002

### R-CLI-012: Every command has a system test

Each registered command has a `SystemTest`-family test in `tests/DevOpsMigrationPlatform.CLI.Migration.Tests/Commands/` that fails with `Assert.Fail` when its environment is absent and asserts observable output (files, records, console text).

- **Why:** commands are the operator surface, so each needs end-to-end proof.
- **Applies to:** system:cli
- **Checked by:** review
- **See:** R-PLT-016

### R-CLI-013: Spectre.Console.Cli and Terminal.Gui only

Commands are built on Spectre.Console.Cli and the TUI on Terminal.Gui; TUI views never write to `Console` directly.

- **Why:** one command framework and one UI toolkit keep rendering consistent and testable.
- **Applies to:** system:cli
- **Checked by:** review
