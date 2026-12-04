---
kind: architecture
system: connectors
prefix: CNX
---

# Connectors architecture

## Parts

| Part | Where | What it does |
| --- | --- | --- |
| Connector interfaces (`IIdentityAdapter`, `IConnectorCapabilityProvider`, `IWorkItemFetchService`) | `src/DevOpsMigrationPlatform.Abstractions.Agent/` | The seams agents call; each connector implements them |
| AzureDevOpsServices connector | `src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/` | .NET 10 adapters over the Azure DevOps REST clients |
| `IAzureDevOpsClientFactory`, `AzureDevOpsRetryPolicy` | `src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/Platform/AzureDevOpsAccess/` | Client creation and the single retry policy for transient failures |
| TeamFoundationServer connector | `src/DevOpsMigrationPlatform.Infrastructure.TfsObjectModel/` | net481 adapters over the TFS Object Model, hosted in the TFS agent |
| `TfsConnectorCapabilityProvider` | `src/DevOpsMigrationPlatform.Infrastructure.TfsObjectModel/Teams/` | Declares the TFS connector's optional capabilities |
| Simulated connector | `src/DevOpsMigrationPlatform.Infrastructure.Simulated/` | Offline, deterministic, in-process source and target for CI |

## How it flows

```mermaid
flowchart LR
  Ext[Agent extension] -- Has capability? --> Cap[IConnectorCapabilityProvider]
  Ext --> Adapter[Connector adapter]
  Adapter --> ADO[AzureDevOpsServices]
  Adapter --> TFS[TeamFoundationServer]
  Adapter --> Sim[Simulated]
  ADO --> Retry[AzureDevOpsRetryPolicy]
```

An agent extension asks the capability provider whether the connector supports an optional capability, and skips the call when it does not.
Each capability has one implementation per connector, and an adapter holds the SDK mechanics for both reading and writing one concern.
During export, an adapter reads from the source; during import, it writes to the target; the two sides do not talk to each other.
Work items are enumerated in date windows under the WIQL result limit, page by page, with continuation tokens the agent stores in the package.
Azure DevOps clients come from `IAzureDevOpsClientFactory`, and transient failures retry through `AzureDevOpsRetryPolicy`.
The TeamFoundationServer connector runs on .NET Framework 4.8.1 inside the TFS agent, on the same seams as the .NET 10 agent.
The Simulated connector produces deterministic data from its configuration, so CI runs every pipeline phase offline.
Source, target and authentication options bind from configuration, and Prepare looks up target identities through the identity adapter.

## Constraints

- R-CON-001: Source and target meet only through the package
- R-CON-010: Every connector implements every capability
- R-CNX-001: Every connector capability exists for all three connectors
- R-CNX-002: Connector interfaces live in the abstractions project
- R-CNX-003: Adapters own SDK mechanics only
- R-CNX-004: List operations page and stream
- R-CNX-005: Azure DevOps clients come from IAzureDevOpsClientFactory
- R-CNX-006: Azure DevOps retry goes through AzureDevOpsRetryPolicy
- R-CNX-012: TFS connectors run only in the TFS agent
- R-CNX-013: .NET 10 runtime projects never reference net481 projects
- R-CNX-014: The TFS agent uses the same seams as the .NET 10 agent
- R-CNX-016: The Simulated connector is CI infrastructure
- R-CNX-018: Simulated output is deterministic from its configuration
- R-CNX-022: Connector code reads options only through IOptions
- R-CNX-025: Source and target types name a registered connector
- S-CNX-001: Identity adapter
- S-CNX-002: Connector capabilities
- S-CNX-003: Work item fetch

## Decisions

- ADR-0007: Compiler-Enforced Project Boundary Topology
- ADR-0013: Simulated Connector as First-Class CI Infrastructure
- ADR-0017: Capability Seam Ethos and TDD Architecture Governance
- ADR-0018: Compatibility-Only Guard Clauses
- ADR-0024: Connector Capability Flags, Team/Comment Extension Seam Contracts, and ADO Pagination Exemptions
- ADR-0028: Module Anatomy: Selection/Data/Processing Configuration Contract (ConfigVersion 2.0)
