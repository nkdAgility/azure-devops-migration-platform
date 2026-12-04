---
kind: architecture
system: agent
prefix: AGT
---

# Agent architecture

## Parts

| Part | Where | What it does |
| --- | --- | --- |
| Migration Agent (`JobAgentWorker`) | `src/DevOpsMigrationPlatform.MigrationAgent/` | .NET 10 host: leases jobs and dispatches capture for net10 connectors |
| TFS Migration Agent (`TfsJobAgentWorker`) | `src/DevOpsMigrationPlatform.TfsMigrationAgent/` | .NET Framework 4.8.1 host for the TeamFoundationServer connector, on the same seams |
| `JobExecutionPlanBuilder` | `src/DevOpsMigrationPlatform.Infrastructure.Agent/Context/` | Builds or reuses the task plan for a job |
| `JobPlanOrchestrator` | `src/DevOpsMigrationPlatform.Infrastructure.Agent/Context/` | Runs the plan in dependency tiers and persists every task status |
| `ICurrentPackageConfigAccessor` | `src/DevOpsMigrationPlatform.Abstractions.Agent/Context/` | Runtime job context: config, job and endpoints while the job runs |
| `CheckpointingService` | `src/DevOpsMigrationPlatform.Infrastructure.Agent/Checkpointing/` | Reads and writes cursors, continuation tokens and the phase record |
| `IModule`, `ICapture` | `src/DevOpsMigrationPlatform.Abstractions.Agent/Modules/` | Five-phase module contract: capture, export, prepare, import, validate |
| Orchestrators (`WorkItemsOrchestrator` and others) | `src/DevOpsMigrationPlatform.Infrastructure.Agent/` | One per concern: entity loop, stage gates, checkpoints, metrics and progress |
| `IModuleExtension` | `src/DevOpsMigrationPlatform.Abstractions.Agent/` | One capability's export and import logic, with its own options |
| Tools (`IFieldTransformTool`, `IIdentityTranslationTool`, `INodeTranslationTool`) | `src/DevOpsMigrationPlatform.Abstractions.Agent/Tools/` | Run-wide singletons for field, identity and path translation |
| `IIdentityMappingService` | `src/DevOpsMigrationPlatform.Abstractions.Agent/Identity/` | Builds and reads the identity mapping |

## How it flows

```mermaid
flowchart TB
  Lease[Lease from control plane] --> Plan[JobExecutionPlanBuilder]
  Plan --> Exec[JobPlanOrchestrator: dependency tiers]
  Exec --> Module[Module: phase entry point]
  Module --> Orch[Orchestrator: loop, gates, cursors]
  Orch --> Ext[Extensions]
  Ext --> Adapter[Connector adapter]
  Ext --> Tool[Tools]
  Ext --> Pkg[IPackageAccess]
  Exec -- worker events --> CP[Control plane]
```

On lease, the agent writes the job's config payload into the package and loads it before any module runs.
`JobExecutionPlanBuilder` builds the task plan, or reuses a persisted one, and `JobPlanOrchestrator` runs it tier by tier.
A task runs once its dependencies complete; a skipped or failed dependency cascades Skipped to the tasks below it, and a crash resets Running tasks to Pending.
Each module is a thin front: it resolves config and endpoints, builds its extension list and hands the work to its orchestrator.
The orchestrator owns one concern across every phase, loops over entities, gates stages, writes cursors and emits metrics and progress.
Each extension carries one capability in both directions and checks connector capability before calling an adapter, skipping what the connector lacks.
Work item import runs in three marked stages, each idempotent, so a resumed import starts at the next stage.
Prepare reads the package and the target, resolves identities and paths, and writes a per-module prepare report.
Task failures land in `.migration/errors.json`, and every status change goes to the control plane as a worker event.

## Constraints

- R-CON-002: Only migration agents write the package
- R-CON-005: Every step resumes from package state
- R-CON-006: One canonical seam per concern
- R-AGT-001: Two agent hosts split by runtime, not by phase
- R-AGT-004: A module is a thin front for its orchestrator
- R-AGT-005: An orchestrator owns one concern's workflow
- R-AGT-006: Every layer carries both directions in one type
- R-AGT-007: Modules are isolated from each other
- R-AGT-010: An extension is one module-neutral capability
- R-AGT-012: The orchestrator selects and orders its extensions
- R-AGT-013: WorkItems import runs in three marked stages
- R-AGT-015: Extensions gate adapter calls on connector capability
- R-AGT-018: A tool is a run-wide singleton service
- R-AGT-019: Module config uses Selection, Data and Processing
- R-AGT-020: Prepare reads the package and the target, never the source
- R-AGT-024: Analysers run after their dependencies and touch no endpoint
- R-AGT-026: The plan executor records task failures
- R-AGT-038: Every module operation has a span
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
- S-AGT-013: Identity translation
- S-AGT-014: Identity mapping

## Decisions

- ADR-0003: Cursor-Based Checkpointing
- ADR-0010: Plan-Driven DAG Execution
- ADR-0012: IModule Five-Phase Contract
- ADR-0014: ICapture: Unified Capture Contract
- ADR-0017: Capability Seam Ethos and TDD Architecture Governance
- ADR-0019: WorkItems Extension Seam and Staged Cursor Pipeline
- ADR-0024: Connector Capability Flags, Team/Comment Extension Seam Contracts, and ADO Pagination Exemptions
- ADR-0026: Tool-Contract Purification: Embedded-Image, Identity-Translation, and Field-Transform Tools
- ADR-0027: Real Teams/Nodes Prepare Validation and Module-Only Dependency Targets
- ADR-0028: Module Anatomy: Selection/Data/Processing Configuration Contract (ConfigVersion 2.0)
- ADR-0030: Team orchestrator unification and phase-neutral WorkItem renames
