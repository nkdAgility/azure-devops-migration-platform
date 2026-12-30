---
purpose: Work item import removes, in the same save, every link it added that a later source revision no longer has, on all three connectors, so the target's links match the source at each revision.
paths:
  - src/DevOpsMigrationPlatform.Abstractions.Agent/WorkItems/**
  - src/DevOpsMigrationPlatform.Abstractions.Storage/IIdMapStore.cs
  - src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/**
  - src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/WorkItems/**
  - src/DevOpsMigrationPlatform.Infrastructure.TfsObjectModel/WorkItems/**
  - src/DevOpsMigrationPlatform.Infrastructure.Simulated/Import/**
  - tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/**
  - tests/DevOpsMigrationPlatform.Infrastructure.Simulated.Tests/**
  - tests/DevOpsMigrationPlatform.Infrastructure.AzureDevOps.Tests/**
  - docs/adr/0037-import-removes-links-the-source-dropped.md
  - docs/specs/agent/**
  - docs/specs/connectors/**
  - specs/232-import-removes-dropped-links/**
---

WKR: WKR-232

## Sources read
- docs/specs/systems.md: the change spans agent (Abstractions.Agent, Infrastructure.Agent), connectors (AzureDevOps, TfsObjectModel, Simulated) and package (Abstractions.Storage, for `IIdMapStore`).
- docs/specs/agent/rules-workitems.md R-AGT-029: links add only missing links and remove links they added that left the snapshot. Import today breaks the second half.
- docs/specs/agent/behaviour-workitems.md: the link behaviours cite R-AGT-029.
- docs/specs/connectors/rules.md and R-CON-010: every connector implements every capability.
- docs/adr/0037 (Accepted 2026-12-07): the seam change, the applied-link store and the diff.
- Issue #232: only `add` on `/relations/-` exists in `AzureDevOpsWorkItemTarget`; TFS was not inspected.

## Scope
- In:
  - the `removedLinks` argument on `IWorkItemTarget.ApplyRevisionAsync`;
  - removal on the Simulated, Azure DevOps and TFS targets;
  - `Get/SetAppliedLinkKeysAsync` on `IIdMapStore`, with the SQLite `applied_links` table;
  - the diff in `WorkItemResolutionProcessor`;
  - tests for: link removed, removed then re-added, child re-parented from P1 to P2, predecessor/successor removed.
- Out:
  - links on create (`CreateFromRevisionAsync` has nothing earlier to remove);
  - links import did not add;
  - the provenance link;
  - export-side changes;
  - migrating stores from before this change (they hold no keys, so nothing is removed until the next save).

## Reproduction

1. On `main`, `AzureDevOpsWorkItemTarget.ApplyRevisionAsync` (AzureDevOpsWorkItemTarget.cs:249-272) builds its patch from field operations and `AddRelationOperations`, which emits only `Operation.Add` on `/relations/-`. No `remove` operation is ever emitted.
2. Import a source item whose revision 1 has a Related link to 202 and whose revision 2 drops it. → The target item still has the Related link to 202.
3. `IWorkItemTarget.ApplyRevisionAsync` has no parameter for removed links. → `SimulatedWorkItemTargetCreateFromRevisionTests.ApplyRevisionAsync_RemovesNamedLinks_AndKeepsTheRest` cannot pass on `main`.

## Vertical slice
### Step 1: a migrator's imported work item loses a link the source removed
- Shows: the target work item's Links tab (Azure DevOps or TFS) and `GetExistingRelationsAsync` on the Simulated target, after `devopsmigration import`.
- Abstractions: `IWorkItemTarget.ApplyRevisionAsync` gains `removedLinks`, and `IIdMapStore` gains `Get/SetAppliedLinkKeysAsync`.
- Agent: `WorkItemResolutionProcessor` diffs the recorded keys against the current ones and saves the new set before the cursor moves.
- Connectors: the Simulated, Azure DevOps and TFS targets remove the named links in the same save.
- Package store: the SQLite `applied_links` table.
- CLI / control plane: not needed: no new command, option or coordination. Import already drives this path.

## Cause

The import seam has no way to remove a link, and import keeps no record of which links it added. So no target can tell a link the source dropped from one it never had. All three targets only add: Azure DevOps emits only `add`, the Simulated target does not track links, and the TFS target only appends to `WorkItem.Links`.

## Proposed fix

As ADR-0037 (Accepted) decides:
1. `IWorkItemTarget.ApplyRevisionAsync` takes `WorkItemRelations removedLinks`, before the cancellation token.
2. `IIdMapStore` gets `GetAppliedLinkKeysAsync(sourceId)` and `SetAppliedLinkKeysAsync(sourceId, keys)`. The SQLite store keeps them in an `applied_links` table and replaces the set in one transaction.
3. `WorkItemResolutionProcessor` builds the current keys from the revision's mapped links, removes the recorded keys that are no longer current, and records the current set after the save and before the cursor moves.
4. Each target removes the named links in the same save, before any adds:
   - Azure DevOps: `remove` on `/relations/{index}`, highest index first.
   - TFS: removes the matching `Links` entries.
   - Simulated: tracks links per item and removes them.

Tests come first:
- link removed;
- link removed then re-added;
- child re-parented from P1 to P2;
- predecessor/successor link removed.

The end-to-end checks are:
- a Simulated import that drops a Related link;
- a live Azure DevOps import of a child re-parented from P1 to P2.

## End-to-end scenarios
- Work-item import, Simulated target: a source item whose revision 2 drops a Related link imports with the link absent after revision 2.
- Work-item import, Azure DevOps target (live): a child re-parented from P1 to P2 ends with only the P2 parent link.

## Rubber duck
Import replays source revisions in order. Each revision saves fields and links in one save on the target. Today it only adds links, so a link the source dropped stays on the target, and a re-parented child keeps its old parent link, or the new parent link is rejected. The fix records, per source item, the keys of the links import applied. At each revision it removes the recorded keys that are no longer in the revision's current set, in the same save and before the adds, and then records the new set.

Gaps the explanation showed:
1. A store written before this change holds no keys, so a resumed old import removes nothing for links added earlier. That is acceptable: it is no worse than today. Recorded under Out.
2. Hierarchy across two items: the child's revision drops P1 and adds P2 in one save. The parent side follows on its own revisions.
3. TFS behaviour is not verified live. It is covered by a unit test of the link matching only.

## Permanent names
- `applied_links` (SQLite table in the id-map store): holds the link keys import applied per source item. It is in the package-side store, so resume reads it (R-CON-005).
- Link key format `<kind>|<type>|<target>` (for example `R|System.LinkTypes.Related|202`): this is stored data, so changing it later means a migration.

## Architecture check
- R-CON-001: kept. Source and target meet only through the package; the keys are in the package-side store.
- R-CON-005: kept. The keys are written before the cursor moves.
- R-CON-006: the seam changes on `IWorkItemTarget` and `IIdMapStore`. Settled by ADR-0037, which Martin accepted.
- R-CON-007: kept. The failing tests already exist on the branch.
- R-CON-010: kept. All three connectors implement it.
- R-AGT-029: this is the rule the item fixes.

Open findings: 0

## Questions
None open.

## Spec

Working spec: `specs/232-import-removes-dropped-links/assessment.md` (the bug assessment the operator approves).

## Slice reached
Slice reached: Step 1 is true through `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/Revisions/WorkItemResolutionProcessor.cs`, the import that diffs the applied keys and passes `removedLinks`.
- Abstractions: `src/DevOpsMigrationPlatform.Abstractions.Agent/WorkItems/IWorkItemTarget.cs` and `src/DevOpsMigrationPlatform.Abstractions.Storage/IIdMapStore.cs`.
- Agent: `WorkItemResolutionProcessor.cs` and `AppliedLinkKeys.cs`.
- Connectors: `SimulatedWorkItemTarget.cs`, `AzureDevOpsWorkItemTarget.cs` and `TfsWorkItemTarget.cs`.
- Package store: `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/Identity/SqliteIdMapStore.cs` (`applied_links`).
- CLI / control plane: not needed: no new command or coordination.

## Output done evidence
- Agent test project: 1342 passed, 0 failed (net10.0).
- Simulated test project: 83 passed, 0 failed. It includes link removed, link removed then re-added, and child re-parented from P1 to P2.
- `SqliteIdMapStoreTests.AppliedLinkKeys_RoundTrip_ReplacesThePreviousSet` passes: the keys survive a reopen.
- `RevisionFolderProcessorTests`: a link that left the snapshot is passed as removed, and the provenance hyperlink is never recorded.
- Live Azure DevOps import (a local workitems-relink scenario in the shared harness): re-parent, late-edited new parent, dropped Related, dropped then restored Related, and dropped predecessor. The late-edited parent first stopped the import with TF201036; it passes with the one-parent rule. A child linked from its parent's side, then moved, also ends with only its new parent.
- admp-checks: connector coverage, test tags and architecture each report 0 open findings (.specify/reviews/admp-*.md).

Confidence: 20%
Reasons:
- The blind review of 5c9f26f9 found that import removes links the source still has after an edit that leaves the links alone. The live package confirms it. The spec is being revised; the results above do not cover that case.
- Simulated, Azure DevOps (patch-building) and the processor diff are each proved by unit tests at the seam.
- The TFS removal is implemented but has no test: the Object Model needs a live server.
- The live Azure DevOps import passed on the test organisations: all 13 items ended with exactly the source's links, and Azure DevOps recorded the removal on each of the 6 items that dropped one.

## Docs updated
- agent: `docs/specs/agent/behaviour-workitems.md`: Import removes links the source dropped
- connectors: `docs/specs/connectors/behaviour.md`: Every target removes the links a revision names
- package: `docs/specs/package/behaviour.md`: The id map keeps the links import applied
