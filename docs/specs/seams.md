---
kind: seams
system: all
prefix: ALL
---

# Seams

Every seam between systems, one row each. The full entry is in the owner's contracts file.

| ID | Seam | Owner | Kind | Consumers | Entry |
| --- | --- | --- | --- | --- | --- |
| S-AGT-001 | Job plan execution | agent | in-process interface | system:agent (`JobAgentWorker`, `TfsJobAgentWorker`) | `agent/contracts.md` |
| S-AGT-002 | Job plan builder | agent | in-process interface | system:agent (`JobAgentWorker`, `TfsJobAgentWorker`) | `agent/contracts.md` |
| S-AGT-003 | Runtime job context | agent | in-process interface | system:agent (modules, tools, checkpointing), system:connectors | `agent/contracts.md` |
| S-AGT-004 | Capture dispatch | agent | in-process interface | system:agent (`JobPlanOrchestrator`) | `agent/contracts.md` |
| S-AGT-005 | Checkpointing | agent | in-process interface | system:agent (job workers, export and import orchestrators) | `agent/contracts.md` |
| S-AGT-006 | Module phase contract | agent | in-process interface | system:agent (`JobPlanOrchestrator`, `JobExecutionPlanBuilder`, `JobAgentWorker`) | `agent/contracts-modules.md` |
| S-AGT-007 | Module orchestrators | agent | in-process interface | system:agent (modules) | `agent/contracts-modules.md` |
| S-AGT-008 | Module extension | agent | in-process interface | system:agent (orchestrators) | `agent/contracts-modules.md` |
| S-AGT-009 | Tools | agent | in-process interface | system:agent (orchestrators, extensions) | `agent/contracts-modules.md` |
| S-AGT-010 | Module anatomy | agent | in-process interface | system:platform (schema generation), system:cli | `agent/contracts-modules.md` |
| S-AGT-011 | Import failure patterns | agent | in-process interface | system:agent (WorkItems prepare), system:cli (readiness report) | `agent/contracts-modules.md` |
| S-AGT-012 | Field transform tool | agent | in-process interface | system:agent (WorkItems) | `agent/contracts-modules.md` |
| S-AGT-013 | Identity translation | agent | in-process interface | system:agent (Teams, WorkItems and Identities orchestrators, revision replay) | `agent/contracts-modules.md` |
| S-AGT-014 | Identity mapping | agent | in-process interface | system:agent (`IdentitiesOrchestrator`, `IdentityMappingValidator`, revision replay) | `agent/contracts-modules.md` |
| S-CNX-001 | Identity adapter | connectors | in-process interface | system:agent (Identities Prepare) | `connectors/contracts.md` |
| S-CNX-002 | Connector capabilities | connectors | in-process interface | system:agent (team and comment extensions) | `connectors/contracts.md` |
| S-CNX-003 | Work item fetch | connectors | in-process interface | system:agent (inventory, export, dependency discovery) | `connectors/contracts.md` |
| S-CP-001 | Worker event channel | control-plane | http | system:agent (`UnifiedWorkerEventWriter`, `ControlPlaneLoggerProvider`, `ControlPlaneTelemetryTimer`, `AgentWorkerBase`) | `control-plane/contracts.md` |
| S-CP-002 | Job read stream | control-plane | http | system:cli | `control-plane/contracts.md` |
| S-CP-003 | Lease | control-plane | http | system:agent (`AgentWorkerBase`, `JobAgentWorker`, `TfsJobAgentWorker`) | `control-plane/contracts.md` |
| S-CP-004 | Job submission | control-plane | http | system:cli | `control-plane/contracts.md` |
| S-PKG-001 | Package access | package | in-process interface | system:agent (modules, orchestrators, workers, checkpointing, phase tracking, package-backed logging) | `package/contracts.md` |
| S-PKG-002 | Package layout | package | file-format | system:agent, system:cli (read-only) | `package/contracts.md` |
