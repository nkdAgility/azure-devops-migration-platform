---
kind: constitution
system: all
prefix: CON
---

# Constitution

### R-CON-001: Source and target meet only through the package

Export writes the package and import reads it; no code path carries data from a source system to a target system directly.

- **Why:** the package is the auditable, resumable source of truth for every migration.
- **Applies to:** system:agent, system:connectors
- **Checked by:** review
- **Source:** ADR-0001, ADR-0002
- **See:** S-PKG-001
- **Forbidden:** a target API call in export code; a source API call in import code.

### R-CON-002: Only migration agents write the package

The Migration Agent and the TFS Migration Agent are the only processes that write package content; the CLI, TUI and control plane read it at most.

- **Why:** one writer keeps the package consistent and resumable.
- **Applies to:** system:cli, system:control-plane, system:agent
- **Checked by:** review
- **Source:** ADR-0005, ADR-0008
- **See:** R-PKG-003, R-ALL-007

### R-CON-003: The control plane coordinates and never executes

The control plane admits, stores, leases and reports jobs; it calls no source or target API, runs no module, reads or writes no package data, caches no package data and unwraps no secret.

- **Why:** execution lives in agents, so the control plane holds no migration logic or migration state.
- **Applies to:** system:control-plane
- **Checked by:** review
- **Source:** ADR-0004
- **Forbidden:** a project reference from a control-plane project to a connector, agent or storage project.

### R-CON-004: Unbounded data is streamed

Revisions, work items and package listings are processed one item at a time from `IAsyncEnumerable<T>`, in enumeration order.

- **Why:** package size is unbounded and memory is not.
- **Applies to:** system:agent, system:connectors, system:package
- **Checked by:** review
- **Source:** ADR-0001, ADR-0003
- **Forbidden:** loading all revisions or work items into memory; sorting an enumeration in memory.

### R-CON-005: Every step resumes from package state

Progress is recorded as cursors and phase state in the package, so re-running any phase skips completed work and is safe to retry.

- **Why:** a crashed agent is replaced and the run continues without data loss.
- **Applies to:** system:agent, system:package
- **Checked by:** review
- **Source:** ADR-0003, ADR-0010
- **See:** R-PKG-006, R-PKG-007, S-AGT-005

### R-CON-006: One canonical seam per concern

Each concern has one runtime seam with one public surface and one engine behind it; modules, orchestrators and extensions consume that seam through thin policy adapters.

- **Why:** a second entry point forks behaviour and defeats resume and review.
- **Applies to:** system:agent, system:connectors, system:package
- **Checked by:** `test:WorkItemsModuleArchitectureTests.WorkItemsModule_UsesSingleWorkItemsOrchestratorAbstraction`; review for other concerns
- **Source:** ADR-0017
- **Forbidden:** a parallel runtime entry point; a concern engine duplicated in an adapter, extension or orchestrator.

### R-CON-007: Behaviour changes start from a failing test

Every behaviour change is driven by a test that fails before the production change and passes after it.

- **Why:** the test proves the change and guards it afterwards.
- **Applies to:** `src/**`
- **Checked by:** skill:nkda-engineering-practice:start-tests-first-session
- **Source:** ADR-0017

### R-CON-008: Every test carries its family and category tags

Every MSTest test method carries a parent family tag (`CodeTest` or `SystemTest`) and one canonical specific category, and behavioural tests are code-first MSTest on the `DevOpsMigrationPlatform.Testing.Dsl` DSL.

- **Why:** tags select the CI tiers and keep each test at its fastest level.
- **Applies to:** `tests/**`
- **Checked by:** `test:TestCategoryTaxonomyArchitectureTests.EveryTestMethod_CarriesParentFamilyAndSpecificCategory`, `test:TestCategoryTaxonomyArchitectureTests.AllTestCategoryStrings_AreCanonical`
- **Forbidden:** Reqnroll, Gherkin `.feature` files, xUnit, NUnit; an agent assigning `SystemTest_Smoke`.

### R-CON-009: Agent telemetry uses the unified worker-event channel

Agents send progress, diagnostics, metrics, task lists and terminal signals only as `WorkerEventBatch` posts to `POST /workers/{workerId}/events` through `IWorkerEventSink`; lease acquisition and the lease heartbeat are the only other agent calls.

- **Why:** one sequenced, replayable channel serves every client.
- **Applies to:** system:agent, system:control-plane
- **Checked by:** `test:AbstractionsPortArchitectureTests.Workers_DoNotInjectConcreteUnifiedWorkerEventWriter`
- **Source:** ADR-0020
- **See:** S-CP-001
- **Forbidden:** any agent-originated POST other than `/workers/{workerId}/events` and the lease heartbeat.

### R-CON-010: Every connector implements every capability

Each source- or target-facing feature works on the Simulated, AzureDevOpsServices and TeamFoundationServer connectors and runs on net481; on TFS a capability is built as far as the TFS Object Model exposes it, and an ADR records each exemption.

- **Why:** an unimplemented connector is silent data loss in a migration.
- **Applies to:** system:connectors, system:agent
- **Checked by:** review
- **Source:** ADR-0013, ADR-0018, ADR-0024
- **Forbidden:** `NotImplementedException`, placeholder returns, or an `#if !NET481` guard that removes a feature.
