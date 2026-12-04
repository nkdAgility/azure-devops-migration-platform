---
kind: architecture
system: all
prefix: ALL
---

# Architecture

## Parts

| Part | System | What it is |
| --- | --- | --- |
| Package | package | The filesystem folder that export writes and import reads, reached through `IPackageAccess` |
| Control plane | control-plane | The coordination service that queues jobs, leases them to agents and stores what agents report |
| Migration Agent | agent | The .NET 10 host that runs plans and modules for the AzureDevOpsServices and Simulated connectors |
| TFS Migration Agent | agent | The .NET Framework 4.8.1 host that runs the same seams for the TeamFoundationServer connector |
| Connectors | connectors | Simulated, AzureDevOpsServices and TeamFoundationServer adapters behind the agent interfaces |
| CLI and TUI | cli | The `devopsmigration` command line and terminal UI that submit jobs and watch them run |
| Platform | platform | Shared abstractions and wire types, configuration, telemetry names, AppHost, ServiceDefaults, schema generator, test DSL and `build.ps1` |

## How it flows

```mermaid
flowchart LR
  CLI[CLI / TUI] -- submit job --> CP[Control plane]
  CP -- job stream --> CLI
  Agent[Migration agents] -- lease --> CP
  Agent -- worker events --> CP
  Src[(Source system)] -- connector read --> Agent
  Agent -- IPackageAccess --> Pkg[(Package)]
  Pkg -- IPackageAccess --> Agent
  Agent -- connector write --> Tgt[(Target system)]
```

The operator writes a JSON config and the CLI submits it to the control plane as a job with a kind and a config payload.
An agent whose connectors cover the job leases it and writes the config into the package before any module runs.
The agent builds a task plan and runs it in dependency tiers through Inventory, Export, Prepare, Import and Validate.
Export reads the source through a connector and writes the package; import reads the package and writes the target through a connector.
Source and target systems meet in the package and nowhere else.
Cursors, continuation tokens, the phase record and the identity map live in the package, so a re-run picks up where the last one stopped.
The agent sends task lists, progress, diagnostics and counters to the control plane through one worker-event channel.
The CLI and TUI read those back from the control plane as one replayable job stream and point reads.
Without `--url`, the CLI starts a local control plane, and the control plane host starts the agents.
Every .NET 10 host takes health and telemetry from ServiceDefaults, and one Aspire AppHost runs the development topology.

## Constraints

- R-CON-001: Source and target meet only through the package
- R-CON-002: Only migration agents write the package
- R-CON-003: The control plane coordinates and never executes
- R-CON-004: Unbounded data is streamed
- R-CON-005: Every step resumes from package state
- R-CON-006: One canonical seam per concern
- R-CON-009: Agent telemetry uses the unified worker-event channel
- R-CON-010: Every connector implements every capability
- R-ALL-007: The TFS agent stays outside the .NET 10 graph
- R-ALL-008: Processes start only through the canonical launchers
- R-ALL-009: .NET 10 hosts take health and telemetry from ServiceDefaults
- R-ALL-010: Shared contracts live in the Abstractions projects
- R-ALL-011: Every run goes CLI to control plane to agent
- S-PKG-001: Package access
- S-CP-001: Worker event channel
- S-CP-002: Job read stream
- S-CP-003: Lease
- S-CP-004: Job submission

## Decisions

- ADR-0001: Source → Files → Target Architecture
- ADR-0002: Filesystem Package as Source of Truth
- ADR-0004: Control Plane Does Not Execute Migrations
- ADR-0005: Agent-Only Package Write Access
- ADR-0006: Three-Channel Observability
- ADR-0007: Compiler-Enforced Project Boundary Topology
- ADR-0008: Configuration Travels in the Package
- ADR-0009: Single Job Class with Kind Discriminator
- ADR-0010: Plan-Driven DAG Execution
- ADR-0017: Capability Seam Ethos and TDD Architecture Governance
- ADR-0020: Unified Worker-Event Channel
