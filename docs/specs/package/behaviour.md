---
kind: behaviour
system: package
prefix: PKG
---

# Package behaviour

### B-PKG-001: Run-related metadata is mirrored after the authoritative write

Persisting metadata with `RelatedToRun` writes the authoritative path, then the run audit path; without it only the authoritative path is written.

- **Proven by:** `test:PackageMetaRoutingTests.PersistMetaAsync_RelatedToRunTrue_WritesAuthoritativeAndRunAuditCopies`, `test:PackageMetaRoutingTests.PersistMetaAsync_RelatedToRunFalse_WritesOnlyAuthoritativeCopy`
- **Seams:** S-PKG-001/G2
- **Rules:** R-PKG-005

### B-PKG-002: Import replays work item folders in ordinal order

Import processes each revision folder in lexicographic order and fails if folders arrive out of order.

- **Proven by:** `test:StreamingImportReplayTests.ImportAsync_ProcessesEachRevision_InLexicographicFolderOrder`, `test:WorkItemOrchestratorFilterTests.ImportAsync_WhenFoldersAreNotLexicographicallyAscending_ThrowsInvalidOperationException`
- **Seams:** S-PKG-002
- **Rules:** R-PKG-009, R-PKG-011

### B-PKG-003: Import resumes mid-folder after the last finished stage

An import interrupted after `AppliedFields` resumes the same folder without repeating finished stages.

- **Proven by:** `test:ImportCursorResumeDslTests.ImportAsync_MidFolderCursor_SkipsCompletedStagesWhenResumedAfterAppliedFields`
- **Rules:** R-PKG-015

### B-PKG-004: Fingerprint mismatch rejects resume

A resume whose saved query fingerprint differs from the current one is rejected and reports both fingerprints.

- **Proven by:** `test:ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_FingerprintMismatch_ReturnsRejected`, `test:ResumableBatchingContractTests.ResumeDecision_Rejected_CarriesFingerprints`
- **Rules:** R-PKG-017

### B-PKG-005: The id map keeps the links import applied

`idmap.db` holds, per source work item, the keys of the links import applied (`applied_links`). Setting them replaces the item's set in one transaction, and they survive a reopen, so a resumed import diffs against what it last saved. A link between two items is recorded for both: the same transaction adds it to, or drops it from, the other item's set.

- **Proven by:** `test:SqliteIdMapStoreTests.AppliedLinkKeys_RoundTrip_ReplacesThePreviousSet`, `test:SqliteIdMapStoreTests.AppliedLinkKeys_LinkBetweenItems_IsRecordedOnBothEnds`
- **Rules:** R-PKG-015
- **Source:** ADR-0037
