# ADR 0037 — Import Removes Links the Source Dropped

## Status

Accepted (approved by Martin 2026-12-07). For #232. Applies R-AGT-029 and the #169 one-save rule.

## Context

Work-item import only ever adds links. When a later source revision drops a link that an earlier revision had, the target keeps it. The target's links become the union of every link ever added, and a re-parented child keeps its old parent, or the new parent link is rejected. R-AGT-029 says links add only missing links and remove links they added that left the snapshot.

## Decision

1. **The seam.** `IWorkItemTarget.ApplyRevisionAsync` takes a new `WorkItemRelations removedLinks` argument, before the cancellation token. The target removes those links in the same save as the revision's other changes, before any adds. One source revision stays one save on the target.
2. **What import added.** `IIdMapStore` records, per source item, the keys of the links import applied: `GetAppliedLinkKeysAsync(sourceId)` and `SetAppliedLinkKeysAsync(sourceId, keys)`. The SQLite store keeps them in an `applied_links` table, replacing the set in one transaction. A key names the link kind, type and target (for example `R|System.LinkTypes.Related|202`, `H|https://example`). The provenance link is never recorded, so it is never removed.
3. **The diff.** `WorkItemResolutionProcessor` builds the revision's current keys from its mapped related links, external links and hyperlinks. The links to remove are the recorded keys minus the current keys. After the save, and before the cursor moves, it records the current keys. A link import never added is never removed.
4. **Every connector (Constitution rule 10).**
   - Azure DevOps: `remove` operations on `/relations/{index}`, highest index first, in the same patch.
   - TFS: the matching `RelatedLink`, `ExternalLink` and `Hyperlink` entries are removed from `WorkItem.Links` before the save.
   - Simulated: links are tracked per item and removed on apply.

## Consequences

- Target links follow the source at every revision, including removed and re-added links and parent moves.
- A resumed import reads the recorded keys from the package-side store, so it resumes from package state (R-CON-005).
- Every `IWorkItemTarget` implementation and test double changes signature.
