---
kind: rules
system: control-plane
prefix: CP
---

# Control plane rules

### R-CP-001: The control plane references no connector or agent project

The control plane project references only `DevOpsMigrationPlatform.Abstractions` and `DevOpsMigrationPlatform.Abstractions.ControlPlane`, so it cannot call a module, run a phase or use a connector SDK.

- **Why:** a coordinator that cannot reach migration code cannot execute migrations.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlane/**`
- **Checked by:** `build:DevOpsMigrationPlatform.ControlPlane`
- **Source:** ADR-0004, ADR-0007
- **See:** R-CON-001, R-CON-003

### R-CP-002: Package cursors, not control plane records, decide resume

The control plane's job, progress and task records are for display; resume reads cursors from the package.

- **Why:** the package is the source of truth and must resume without the control plane.
- **Applies to:** system:control-plane
- **Checked by:** review
- **Source:** ADR-0003, ADR-0004
- **See:** R-CON-005

### R-CP-003: The control plane routes the config payload opaquely

The control plane stores and forwards `Job.ConfigPayload` as text and never deserialises, logs, exposes or rewrites its fields.

- **Why:** credentials and settings in the payload belong to the agent that resolves them.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlane/**`, `src/DevOpsMigrationPlatform.ControlPlaneHost/**`
- **Checked by:** review
- **Source:** ADR-0004, ADR-0008
- **See:** R-ALL-001

### R-CP-004: The diagnostics stream carries customer data

Diagnostic records that the control plane stores and serves may contain customer data, and operators and code treat them as customer data.

- **Why:** agents forward every log record, with its classification label, to the control plane for operators.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlane/Controllers/DiagnosticsController.cs`, `src/DevOpsMigrationPlatform.ControlPlane/Jobs/DiagnosticLogStore.cs`
- **Checked by:** review
- **Source:** ADR-0005
- **See:** R-ALL-003, R-ALL-005

### R-CP-005: One control plane instance per deployment

A deployment runs one control plane instance: job, lease and telemetry stores are in memory and are lost on restart, while the package keeps the migration state.

- **Why:** a second instance would split leases and lose events.
- **Applies to:** system:control-plane
- **Checked by:** review
- **Source:** ADR-0004
- **See:** R-PKG-001

### R-CP-006: Job and lease state change only through their stores

Job state changes go through `IJobStore`, and lease records through `ILeaseJobResolver`; no controller or service keeps its own job or lease state.

- **Why:** one store per concern keeps every client reading the same job state.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlane/**`
- **Checked by:** review
- **Source:** ADR-0004

### R-CP-007: The control plane host spawns the TFS agent once, as a process

`AgentLifecycleService` spawns the net481 TFS agent (`tfsmigration.exe`) once at start, when the file exists and `AgentLifecycle:SpawnTfsAgent` is not false, and never restarts it; the .NET 10 agent alone is restarted with back-off.

- **Why:** the TFS agent is optional, runs only on Windows beside the host, and has no container image.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlaneHost/AgentLifecycle/AgentLifecycleService.cs`
- **Checked by:** review
- **Source:** ADR-0018
- **See:** R-ALL-007, R-ALL-008

### R-CP-008: A job that spans agents runs as dependent sub-jobs

A migration whose source and target connectors need different agents is queued as one parent job with dependent Export, Prepare and Import child jobs; the control plane holds each child until the job it depends on completes, and fails it if that job fails.

- **Why:** no single agent can run both connectors, and the package is the hand-off between them.
- **Applies to:** system:control-plane, system:cli
- **Checked by:** review
- **Source:** ADR-0035
- **See:** R-CON-001, R-CON-005
- **Forbidden:** one job carrying both connectors when they need different agents.
