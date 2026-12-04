---
kind: contracts
system: connectors
prefix: CNX
---

# Connector contracts

### S-CNX-001: Identity adapter

The connector-specific lookup of target identities that Prepare uses to match source identities.

- **Owner:** system:connectors, `src/DevOpsMigrationPlatform.Abstractions.Agent/Identity/IIdentityAdapter.cs`
- **Consumers:** system:agent (Identities Prepare)
- **Kind:** in-process interface
- **Surface:** `IIdentityAdapter.FindByUpnAsync`, `IIdentityAdapter.FindByDisplayNameAsync`, `IdentityCandidate`, `CompositeIdentityAdapter`, `AddIdentityAdapter`
- **Guarantees:**
  1. `CompositeIdentityAdapter` dispatches on the target connector type; each connector registers one adapter with `AddIdentityAdapter`.
  2. Each adapter lives in its own connector project, with no `#if` guards.
  3. An adapter never throws for a query it cannot answer; it returns no candidates and logs a structured warning.
- **Forbidden:** calls to the adapter outside Prepare.
- **Checked by:** `test:SimulatedIdentityAdapterTests.FindByUpnAsync_CaseInsensitive`, `test:TfsIdentityAdapterTests.FindByUpnAsync_ReturnsEmpty_AndLogsWarning`
- **Source:** ADR-0024
- **See:** S-AGT-013

### S-CNX-002: Connector capabilities

Each connector declares which optional capabilities it supports; extensions gate on the declaration.

- **Owner:** system:connectors, `src/DevOpsMigrationPlatform.Abstractions.Agent/IConnectorCapabilityProvider.cs`
- **Consumers:** system:agent (team and comment extensions)
- **Kind:** in-process interface
- **Surface:** `ConnectorCapability` (BoardColumns, BoardRows, CardRules, Backlogs, TaskboardColumns, TeamSettings, TeamIterations, TeamMembers, TeamCapacity, TeamAreaPaths, WorkItemComments, and the composites BoardConfig and TeamCapabilities), `IConnectorCapabilityProvider.Has`
- **Guarantees:**
  1. Extensions check `Has(capability)` before calling an optional connector seam.
  2. A connector registers its capabilities explicitly at startup; a capability it does not register is false.
  3. `Has` on a composite is true only when every flag in it is declared.
- **Forbidden:** null checks or try/catch to detect a capability; a null adapter in place of an undeclared capability.
- **Checked by:** `test:ConnectorCapabilityTests.StaticProvider_WithBoardConfigComposite_ReturnsTrueForGranularFlags`, `test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport`
- **Source:** ADR-0024
- **See:** R-CNX-001

### S-CNX-003: Work item fetch

The scoped, resumable enumeration of source work items by WIQL date window.

- **Owner:** system:connectors, `src/DevOpsMigrationPlatform.Abstractions.Agent/Export/IWorkItemFetchService.cs`
- **Consumers:** system:agent (inventory, export, dependency discovery)
- **Kind:** in-process interface
- **Surface:** `IWorkItemFetchService.FetchAsync`, `IWorkItemFetchService.EvaluateResumeDecisionAsync`, `FetchedWorkItem`, `IQueryFingerprintService`, `ResumeDecision`, `WorkItemQueryWindowStrategy`
- **Guarantees:**
  1. Results stream batch by batch; no full result set is held in memory.
  2. Only the requested fields are fetched, and relations are never expanded.
  3. A saved continuation token resumes after its position, with an inclusive changed-date boundary; duplicates pass through to the caller.
  4. A token whose query fingerprint differs is rejected before any fetch.
  5. No window yields more than the WIQL result limit.
- **Forbidden:** sorting the full result set in memory.
- **Checked by:** `test:AzureDevOpsWorkItemFetchServiceTests.FetchAsync_TwoWindows_StreamsItemsPerBatch`, `test:ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_FingerprintMismatch_ReturnsRejected`
- **Source:** ADR-0003, ADR-0024
- **See:** R-CON-004, R-CON-005, S-AGT-005
