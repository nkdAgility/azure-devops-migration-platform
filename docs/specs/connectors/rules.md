---
kind: rules
system: connectors
prefix: CNX
---

# Connector rules

### R-CNX-001: Every connector capability exists for all three connectors

Each source and target capability has a Simulated, AzureDevOpsServices and TeamFoundationServer implementation that calls the real system API; a reduced result is allowed only where that API has no such operation, recorded in an ADR and logged as a structured warning in code.

- **Why:** a capability that works on one connector only breaks migrations from the others.
- **Applies to:** system:connectors
- **Checked by:** `skill:cover-every-variant`
- **Source:** ADR-0013, ADR-0018
- **See:** R-CON-010, S-CNX-002
- **Forbidden:** stubs, placeholders, null adapters, `#if !NET481` guards or capability flags set to false where the API supports the operation; adding to the known TFS gaps.

### R-CNX-002: Connector interfaces live in the abstractions project

Connector interfaces (`I{Domain}Adapter`, `IWorkItemRevisionSource`, `IWorkItemTarget`, `IWorkItemFetchService`) are declared in `DevOpsMigrationPlatform.Abstractions.Agent` and implemented only in the three connector projects; agent code reaches the Azure DevOps and TFS Object Model APIs only through them.

- **Why:** modules depend on the abstraction and never on a connector project.
- **Applies to:** system:connectors, system:agent
- **Checked by:** review
- **Source:** ADR-0007, ADR-0017, ADR-0023

### R-CNX-003: Adapters own SDK mechanics only

An adapter makes the system calls for one domain, with its read and write methods on one type; it holds no orchestration, sequencing, transformation or phase policy.

- **Why:** policy lives once in the agent; a connector that adds policy diverges from the others.
- **Applies to:** system:connectors
- **Checked by:** review
- **Source:** ADR-0017
- **See:** R-CON-006
- **Forbidden:** modules or orchestrators calling a system SDK directly.

### R-CNX-004: List operations page and stream

Connector list operations request results page by page and yield them lazily; an endpoint with no paging parameters is listed as an exemption in ADR-0024.

- **Why:** unbounded list calls fail on large organisations and break streaming.
- **Applies to:** system:connectors
- **Checked by:** `test:AdoPaginationExemptionContractTests.ExemptedCallSites_CarryPaginationExemptionMarker`, `test:AdoPaginationExemptionContractTests.Adr0024_DocumentsPaginationExemptionsWithApiEvidence`
- **Source:** ADR-0024
- **See:** R-CON-004, B-CNX-007

### R-CNX-005: Azure DevOps clients come from IAzureDevOpsClientFactory

Every AzureDevOpsServices connector method calls the API through a client obtained from `IAzureDevOpsClientFactory`.

- **Why:** one factory owns credentials, connection reuse and retry.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/**`
- **Checked by:** review
- **Source:** ADR-0013
- **Forbidden:** `new VssConnection` outside `AzureDevOpsClientFactory`; hard-coded results that do not call the API.

### R-CNX-006: Azure DevOps retry goes through AzureDevOpsRetryPolicy

Transient Azure DevOps failures are retried with back-off through `AzureDevOpsRetryPolicy`.

- **Why:** one retry policy keeps back-off behaviour consistent and testable.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/**`
- **Checked by:** `test:RetryPolicyTests.HttpRetryPolicy_RetriesThreeTimes_WhenConsecutive5xx`
- **Source:** ADR-0017
- **See:** B-CNX-002
- **Forbidden:** retry policies built inline in connector classes.

### R-CNX-007: Credentials are never hard-coded or logged

Connectors take credentials only from the job's endpoint options and never write them to logs, telemetry or the package.

- **Why:** connector logs flow to the control plane and the package.
- **Applies to:** system:connectors
- **Checked by:** review
- **Source:** ADR-0013, ADR-0018
- **See:** R-CNX-027

### R-CNX-008: Work item and revision identifiers are never metric tags

Connector metrics carry no high-cardinality identifiers such as work item IDs or revision indexes as tags.

- **Why:** high-cardinality tags overload the metric backend.
- **Applies to:** system:connectors
- **Checked by:** review
- **Source:** ADR-0011

### R-CNX-009: Every connector method has a test

Each public connector method is exercised by a test, and each AzureDevOpsServices capability also has a `SystemTest`-family test that proves its real side effect.

- **Why:** untested connector methods hide stubs.
- **Applies to:** system:connectors
- **Checked by:** review
- **Source:** ADR-0013

### R-CNX-010: Known blocking API errors propagate

`TF51005` (field missing in the target) and `VS30063` (authentication failed) are never caught in connector code.

- **Why:** either error makes the whole import invalid.
- **Applies to:** system:connectors
- **Checked by:** `test:QueueCommandTests.Queue_Import_ADO_Fixture_FieldMissing_WritesErrorsJson`
- **Source:** review
- **See:** R-AGT-025
- **Forbidden:** catch-and-return or log-only handling of a blocking error in a connector.

### R-CNX-011: Export selection comes from module configuration

The AzureDevOpsServices export reads its work item selection from the module's `Selection` options and writes only to the package.

- **Why:** selection belongs to the module so every connector honours it the same way.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/**`
- **Checked by:** review
- **Source:** ADR-0028
- **See:** R-CON-001

### R-CNX-012: TFS connectors run only in the TFS agent

TeamFoundationServer connectors and the TFS Object Model target net481 and live only in `DevOpsMigrationPlatform.Infrastructure.TfsObjectModel` and `DevOpsMigrationPlatform.TfsMigrationAgent`.

- **Why:** the TFS Object Model exists only on .NET Framework on Windows.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.TfsObjectModel/**`, `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** `build:DevOpsMigrationPlatform.Infrastructure.TfsObjectModel`
- **Source:** ADR-0018

### R-CNX-013: .NET 10 runtime projects never reference net481 projects

.NET 10 hosts start the TFS agent as a separate process and never reference `DevOpsMigrationPlatform.TfsMigrationAgent` or `DevOpsMigrationPlatform.Infrastructure.TfsObjectModel`; the build tool `DevOpsMigrationPlatform.SchemaGenerator` is the one exception, for options schema generation.

- **Why:** a project reference would break the build and the runtime isolation.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlaneHost/**`, `src/DevOpsMigrationPlatform.CLI.Migration/**`, `src/DevOpsMigrationPlatform.MigrationAgent/**`
- **Checked by:** review
- **Source:** ADR-0007, ADR-0018

### R-CNX-014: The TFS agent uses the same seams as the .NET 10 agent

The TFS agent dispatches through the same module seam, reaches the package only through `IPackageAccess`, and ships telemetry through `UnifiedWorkerEventWriter`.

- **Why:** both agents must share one package boundary and one event channel.
- **Applies to:** `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** `test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis`
- **Source:** ADR-0016, ADR-0018, ADR-0020
- **See:** R-PKG-003, R-CON-009

### R-CNX-015: The TFS agent takes only all-TFS jobs

The TFS agent advertises the single capability `TeamFoundationServer` and is leased only jobs whose source and target are both TeamFoundationServer; it handles Export, Import (work items only), Inventory and Dependencies.

- **Why:** the control plane routes each job to an agent that can run every connector in it.
- **Applies to:** `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** `test:TfsJobAgentWorkerTests.Capabilities_ReturnsTfs`
- **Source:** ADR-0018

### R-CNX-016: The Simulated connector is CI infrastructure

The Simulated connector registers through the same seams as real connectors, and every capability the AzureDevOpsServices connector implements has a `Simulated{Domain}Adapter` counterpart.

- **Why:** a bypass or a missing counterpart lets tests pass on paths production never takes.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** review
- **Source:** ADR-0013, ADR-0017

### R-CNX-017: Simulated sources yield at least two items

Every Simulated source yields at least two items per enumeration.

- **Why:** an empty source makes downstream tests pass without testing anything.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** `test:InventoryServiceTests.RunCaptureAsync_AllConnectorTypes_ReturnAtLeastTwoItems`
- **Source:** ADR-0013

### R-CNX-018: Simulated output is deterministic from its configuration

The same Simulated configuration produces the same data; nothing is random outside the configured generator and nothing depends on the wall clock.

- **Why:** tests and resume checks compare output across runs.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** `test:SimulatedWorkItemRevisionSourceTests.GetRevisionsAsync_RevisionsAreDeterministic`
- **Source:** ADR-0013
- **See:** B-CNX-004, B-CNX-012

### R-CNX-019: Simulated connectors stay in process

Simulated connectors make no network calls; the Simulated target records every write in an inspectable collection and never asserts internally.

- **Why:** the Simulated connector is the offline test double for the whole pipeline.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** `test:SimulatedDependencyDiscoveryServiceFactoryTests.DiscoverDependenciesAsync_WithSimulatedConnector_ReturnsEmptySequenceWithoutNetworkCall`
- **Source:** ADR-0013
- **See:** B-CNX-006

### R-CNX-020: Simulated progress matches real granularity

Simulated sources and targets emit progress events at the same granularity as real connectors.

- **Why:** UI and telemetry tests depend on realistic event streams.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** `test:SimulatedImportTests.ImportAsync_EmitsOneProgressEvent_PerWorkItem`
- **Source:** ADR-0020

### R-CNX-021: Simulated dependency analysis never overrides a real connector

`AddSimulatedDependencyAnalysis` registers `SimulatedDependencyDiscoveryServiceFactory` with `TryAddSingleton`, so an Azure DevOps factory wins, and the Simulated analysis returns no links.

- **Why:** dependency analysis must run offline without overriding the real connector.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** `test:SimulatedDependencyDiscoveryServiceFactoryTests.SimulatedFactory_CanBeResolvedFromKeyedDI_WithoutExternalConnectivity`
- **Source:** review
