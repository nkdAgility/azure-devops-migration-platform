---
kind: readme
system: agent
prefix: AGT
---

# Agent

## Is

The two migration agent hosts and everything they run: the plan executor, the runtime job context,
checkpointing, and the modules (WorkItems, Identities, Nodes, Teams) with their orchestrators,
extensions and tools. The agent is the only writer of the package.

## Does

- Builds or reuses a task plan for each job and runs it in dependency tiers, persisting every status.
- Loads the job's config from the package and exposes it, the job and its endpoints only while the job runs.
- Runs each module's capture, export, prepare, import and validate phases through one orchestrator per concern.
- Reads and writes resume cursors, continuation tokens and the migrate phase record through the package.
- Translates identities, area and iteration paths and fields through run-wide tools.
- Writes per-module prepare reports and records task failures in `.migration/errors.json`.
- Runs net10 connectors in the Migration Agent and the TeamFoundationServer connector in the net481 TFS Migration Agent.

## Owns seams

- S-AGT-001: Job plan execution
- S-AGT-002: Job plan builder
- S-AGT-003: Runtime job context
- S-AGT-004: Capture dispatch
- S-AGT-005: Checkpointing
- S-AGT-006: Module phase contract
- S-AGT-007: Module orchestrators
- S-AGT-008: Module extension
- S-AGT-009: Tools
- S-AGT-010: Module anatomy
- S-AGT-011: Import failure patterns
- S-AGT-012: Field transform tool
- S-AGT-013: Identity translation
- S-AGT-014: Identity mapping

## Consumes

- S-PKG-001 and S-PKG-002 for every package read and write.
- S-CP-001 (worker-event channel) and S-CP-003 (job lease) for task lists, progress and terminal state.
- Connector adapters and clients: S-CNX-001 (identity adapter), S-CNX-002 (connector capabilities), S-CNX-003 (work item fetch).

## Read next

- `rules.md` (runtime and modules), `rules-workitems.md` (work items, identities, tools), `rules-observability.md`.
- `contracts.md` (runtime seams) and `contracts-modules.md` (module seams).
- `behaviour.md`, `behaviour-workitems.md` and `behaviour-modules.md` for proven behaviour.
- ADR-0003, ADR-0010, ADR-0012, ADR-0014, ADR-0017, ADR-0019, ADR-0024, ADR-0026, ADR-0027, ADR-0028.
