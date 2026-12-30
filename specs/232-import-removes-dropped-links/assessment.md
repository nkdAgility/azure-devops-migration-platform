# Bug assessment: #232 import never removes links that the source removed

- **Verdict**: valid

## Reproduction
1. On `main`, `AzureDevOpsWorkItemTarget.ApplyRevisionAsync` (AzureDevOpsWorkItemTarget.cs:249-272) builds its patch from field operations and `AddRelationOperations`, which emits only `Operation.Add` on `/relations/-`. No `remove` operation is ever emitted.
2. Import a source item whose revision 1 has a Related link to 202 and whose revision 2 drops it. → The target item still has the Related link to 202.
3. `IWorkItemTarget.ApplyRevisionAsync` has no parameter for removed links. → `SimulatedWorkItemTargetCreateFromRevisionTests.ApplyRevisionAsync_RemovesNamedLinks_AndKeepsTheRest` cannot pass on `main`.

## Root Cause Hypothesis
The import seam has no way to remove a link, and import keeps no record of which links it added. So no target can tell a link the source dropped from one it never had. All three targets only add: Azure DevOps emits only `add`, the Simulated target does not track links, and the TFS target only appends to `WorkItem.Links`.

## Proposed Remediation
As ADR-0037 (Accepted) decides:
1. `IWorkItemTarget.ApplyRevisionAsync` takes `WorkItemRelations removedLinks`, before the cancellation token.
2. `IIdMapStore` gets `GetAppliedLinkKeysAsync(sourceId)` and `SetAppliedLinkKeysAsync(sourceId, keys)`. The SQLite store keeps them in an `applied_links` table and replaces the set in one transaction.
3. `WorkItemResolutionProcessor` builds the current keys from the revision's mapped links, removes the recorded keys that are no longer current, and records the current set after the save and before the cursor moves.
4. Each target removes the named links in the same save, before any adds:
   - Azure DevOps: `remove` on `/relations/{index}`, highest index first.
   - TFS: removes the matching `Links` entries.
   - Simulated: tracks links per item and removes them.
5. A parent's link to a child that import has already given another parent is left out, and the child's own revision makes the move. Reason: Azure DevOps lists a moved child on its new parent's last revision, even one older than the move, and refuses a second parent (TF201036), which stopped the whole import in the live check.
6. A link between two items is recorded for both of them, whichever item's revision added it, and dropped for both when either drops it. The `IIdMapStore` methods and the key format stay as they are. Reason: when a parent added the child, the child's own record lacked that parent, so the child's move to a new parent did not remove the old one.

Tests come first:
- link removed;
- link removed then re-added;
- child re-parented from P1 to P2;
- predecessor/successor link removed.

The end-to-end checks are:
- a Simulated import that drops a Related link;
- a live Azure DevOps import of a child re-parented from P1 to P2.

## Assumptions
- Import replays each item's revisions in order, so the recorded keys always belong to the item's previous revision. Validated: `WorkItemResolutionProcessor` applies revisions in order and moves the cursor only after each save.
- The TFS Object Model lets `WorkItem.Links` entries be removed before `Save()`. Validated: `LinkCollection.Remove` is part of the TFS client API that `TfsWorkItemTarget` already uses to add links.
- Azure DevOps accepts `remove` on `/relations/{index}` in the same patch as adds. Validated: the documented JSON Patch operation for work-item relations in the REST API.

## Open Questions
None.
