# Bug assessment: #232 import never removes links that the source removed

- **Verdict**: valid

## Reproduction
1. On `main`, `AzureDevOpsWorkItemTarget.ApplyRevisionAsync` (AzureDevOpsWorkItemTarget.cs:249-272) builds its patch from field operations and `AddRelationOperations`, which emits only `Operation.Add` on `/relations/-`. No `remove` operation is ever emitted.
2. Import a source item whose revision 1 has a Related link to 202 and whose revision 2 drops it. → The target item still has the Related link to 202.
3. `IWorkItemTarget.ApplyRevisionAsync` has no parameter for removed links. → `SimulatedWorkItemTargetCreateFromRevisionTests.ApplyRevisionAsync_RemovesNamedLinks_AndKeepsTheRest` cannot pass on `main`.

## Root Cause Hypothesis
The import seam has no way to remove a link, and import keeps no record of which links it added. So no target can tell a link the source dropped from one it never had. All three targets only add: Azure DevOps emits only `add`, the Simulated target does not track links, and the TFS target only appends to `WorkItem.Links`.

## What the first build got wrong
Both exporters write only the links a revision added since the one before it, not all the links it had. The first build read that list as all of them, so any later edit that left the links alone made import remove links the source still had. The live package of 2026-12-30 shows it: item 79254's description edit was exported with no links while it still had its child.

## Proposed Remediation
1. **Export says what was removed.** Each revision in `revision.json` gets `RemovedLinks`: the related, external and hyperlink links the previous revision had and this one does not. `RelatedLinks`, `ExternalLinks` and `Hyperlinks` keep their meaning, the links the revision added. The Azure DevOps and TFS exporters write it, and the Simulated source can produce it.
2. **Import removes exactly those.** `WorkItemResolutionProcessor` removes the links in `RemovedLinks` that import itself added. A revision without `RemovedLinks`, as in every package exported before this change, removes nothing, so an old package never loses a link; it must be exported again to have dropped links removed.
3. **Only links import added are recorded.** `IWorkItemTarget.ApplyRevisionAsync` keeps `WorkItemRelations removedLinks` and now returns the links it added. A link already on the target is neither recorded nor removed. `IIdMapStore` keeps the record in `applied_links`; each revision adds what it added and drops what it removed.
4. **A link between two items is recorded for both**, whichever item's revision added it, and dropped for both when either drops it.
5. **One parent at a time.** A parent's link to a child that import has already given another parent is left out, and the child's own revision makes the move. Azure DevOps lists a moved child on its new parent's last revision, even one older than the move, and refuses a second parent (TF201036).
6. **Each target removes the named links before any adds, in the same save as the adds.**
   - Azure DevOps: `remove` on `/relations/{index}`, highest index first, in a patch that starts with a `test` on `/rev`. If the item changed in between, import reads it again and retries.
   - TFS: removes the matching `Links` entries, related links included. TFS still saves fields separately, before the links.
   - Simulated: tracks links per item and removes them.

Tests come first:
- export writes a removed link of each kind, and none when the links did not change;
- an edit that leaves the links alone removes nothing;
- a package without `RemovedLinks` removes nothing;
- link removed;
- link removed then re-added;
- child re-parented from P1 to P2, with the link added from the child's side and from the parent's side;
- predecessor/successor link removed;
- a link already on the target is never removed;
- the target item changes between import's read and its save;
- TFS link matching picks out related, external and hyperlink entries.

The end-to-end checks are:
- a Simulated import that drops a Related link;
- a live Azure DevOps import of a child re-parented from P1 to P2;
- the same live import, with an item edited after its link was added: it keeps the link.

## New permanent names
- `RemovedLinks` in `revision.json` and on `WorkItemRevision`

## Assumptions
- Import replays each item's revisions in order. Validated: `WorkItemResolutionProcessor` applies revisions in order and moves the cursor only after each save.
- Each exporter has the previous revision's links when it writes a revision. Validated: both already compare with it to leave out unchanged links.
- `WorkItem.Links` entries can be removed before `Save()`. Not validated: there is no TFS server to run it on; `LinkCollection.Remove` is part of the TFS client API.
- Azure DevOps accepts `remove` on `/relations/{index}` in the same patch as adds. Validated: the live imports of 2026-12-30 did it.

## Open Questions
None.
