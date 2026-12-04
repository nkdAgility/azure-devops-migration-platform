# Reconcile report: package (PKG), pilot

Worktree HEAD of `228-adopt-nkda-speckit`. Every verdict below was checked against code by reading it.
Paths are repo-relative. Short names used in evidence:

- `IPA` = `src/DevOpsMigrationPlatform.Abstractions.Storage/IPackageAccess.cs`
- `APA` = `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/ActivePackageAccess.cs`
- `PPR` = `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/PackagePathRouter.cs`
- `IAS` = `src/DevOpsMigrationPlatform.Abstractions.Storage/IArtefactStore.cs`
- `IVT` = `src/DevOpsMigrationPlatform.Abstractions.Storage/InternalsVisibleTo.cs`
- `CKS` = `src/DevOpsMigrationPlatform.Infrastructure.Agent/Checkpointing/CheckpointingService.cs`
- `JAW` = `src/DevOpsMigrationPlatform.MigrationAgent/JobAgentWorker.cs`
- `FSAS` = `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/FileSystemArtefactStore.cs`
- `WEO` = `src/DevOpsMigrationPlatform.Infrastructure.Agent/Export/WorkItemExportOrchestrator.cs`
- Test root `T` = `tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/`

Source files (all under `.agents/`): PR `20-guardrails/domains/package-rules.md`, PBC `10-contracts/specs/package-boundary-contract.md`,
PPC `10-contracts/specs/package-persistence-contract.md`, CPT `10-contracts/specs/checkpoint-phase-tracking-contract.md`,
PFS `30-context/domains/package-format-summary.md`, PM `30-context/domains/package-manager.md`,
MPC `30-context/domains/migration-package-concept.md`, CS `30-context/domains/checkpointing-summary.md`,
WFS `30-context/domains/workitems-format-summary.md`, SC `10-contracts/seam-catalog.yaml` (package row), SF `10-contracts/surface-catalog.yaml` (package_access row).

## Key findings from the code (drive most verdicts)

1. **The caller surface is wider than every source says.** `IPA:15-96` also has `EnumerateAllAsync`, `RequestIndexAsync`/`PersistIndexAsync` (`PackageIndexContext`), `OpenNativeDatabaseAsync`, `AcquireLockAsync` and `ResetMetaAsync`. No source lists the index, native-database, lock or reset verbs.
2. **"Delete is not on the caller surface" is false as written.** `IPA:83 ResetMetaAsync` deletes metadata (`APA:287-315`), and ADR-0025 accepts it. Content delete is absent.
3. **Store primitives are compiler-hidden.** `IArtefactStore`, `IStateStore` and `IPackageStoreFactory` are `internal` (`IAS:28`, `IStateStore.cs:12`, `IPackageStoreFactory.cs:10`), visible only to `Infrastructure.Storage.FileSystem` (`IVT:6`). Rule R-PKG-003 is enforced by the build, not only by the regex test.
4. **The phase record lives at `.migration/Checkpoints/job.phase.json`** (`PPR:16`), not `.migration/job.phase.json` (CS:63, CPT:30/37).
5. **Run audit copies of plan and config are `.migration/runs/<runId>/audit/migration-plan.json` and `.../audit/migration-config.json`** (`PPR:31-33`). `runs/<runId>/config.json` is the separate run config snapshot (`PPR:35,231`) and `runs/<runId>/job.json` the job descriptor (`PPR:34,222`). PFS:24-27 is wrong.
6. **Cursor reads are project → org → package, with no legacy root probe** (`CKS:236-271`; test `CheckpointingServiceTests.ReadCursorAsync_WhenActionQualifiedKeyIsMissing_DoesNotProbeLegacyRootKeys`). MPC:13 "(→ legacy root checkpoints)" is false.
7. **Org scope exists in code** (`PPR:188-203`, `CKS:243`) but PBC:22 and PFS:7-9 omit it.
8. **Attachments sit directly in the revision folder, with no `attachments/` sub-folder** (`src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/Attachments/WorkItemAttachmentAddress.cs:12`, used by `WEO:1087`). PR:45 and PFS:64 are wrong; WFS:39 is right.
9. **The cursor stage list has six values, `AppliedComments` included** (`src/DevOpsMigrationPlatform.Abstractions.Agent/Checkpointing/CursorStage.cs`). CS:40-45 lists five.
10. **Nothing writes `manifest.json`.** Only `PackageValidator` reads it (`src/DevOpsMigrationPlatform.Infrastructure.Agent/Validation/PackageValidator.cs:65-88,138`) and requires only `schemaVersion`. The fields in MPC:15 (`packageVersion`, `toolVersion`, `runId`, `configHash`, ...) exist nowhere in `src/`.
11. **`AzureBlobArtefactStore` does not exist.** `src/DevOpsMigrationPlatform.Infrastructure.Storage.AzureBlob/` holds only a `.csproj` and `AGENTS.md`, yet `IAS:12` and PPC:11 name the class.
12. **The 260-character limit (PR:29) is contradicted by the code,** which deliberately uses `\\?\` extended-length paths (`FSAS:27-33`). Test `ActivePackageAccessLongPathTests.OpenNativeDatabaseAsync_WhenSidecarWouldExceedMaxPath_UsesExtendedLengthDataSource` proves this.
13. **The revision-folder ticks are zero-padded to 20 digits** (`WEO:1042`, `D20`). That padding is what makes lexicographic order equal chronological order, and no source says it.
14. **Enumeration is ordinal and per directory, files before sub-directories** (`FSAS:136-154`). That gives lexicographic order for the WorkItems tree, where each level holds only folders. Proven by `FileSystemArtefactStoreTests.EnumerateAsync_FilesInSiblingDirectories_ReturnedInLexicographicOrder`.
15. **Stale code comments** name `IArtefactStore` as the module seam (`src/DevOpsMigrationPlatform.Infrastructure.Agent/Export/SqliteWorkItemProgressStore.cs:~27`) and name `AzureBlobArtefactStore` (`IAS:12`).

## 1. Coverage table

| Source | Statements | keep | correct | change the code | drop | merge |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| PR package-rules.md | 30 | 9 | 7 | 0 | 5 | 9 |
| PBC package-boundary-contract.md | 12 | 2 | 3 | 0 | 4 | 3 |
| PPC package-persistence-contract.md | 5 | 1 | 2 | 1 | 0 | 1 |
| CPT checkpoint-phase-tracking-contract.md | 5 | 1 | 3 | 0 | 0 | 1 |
| PFS package-format-summary.md | 20 | 6 | 7 | 0 | 1 | 6 |
| PM package-manager.md | 26 | 3 | 4 | 0 | 6 | 13 |
| MPC migration-package-concept.md | 9 | 2 | 3 | 1 | 0 | 3 |
| CS checkpointing-summary.md | 19 | 6 | 4 | 0 | 0 | 9 |
| WFS workitems-format-summary.md | 11 | 2 | 0 | 0 | 2 | 7 |
| SC seam-catalog.yaml (package) | 3 | 0 | 1 | 0 | 0 | 2 |
| SF surface-catalog.yaml (package_access) | 5 | 0 | 1 | 0 | 0 | 4 |
| **Total** | **145** | **32** | **35** | **2** | **18** | **58** |

Note: WFS:43-49 (comments, deleted comments, inline capture) are MOD statements. They are counted as `merge` into the MOD reconcile, not judged here.

## 2. Statement table

### PR package-rules.md

| Line | Statement (short) | Verdict | Evidence | Target | Work item |
| --- | --- | --- | --- | --- | --- |
| 7 | Package is source of truth; no authoritative state in memory/DB/services | keep | ADR-0002; resume reads package only `CKS:56-71`; SQLite DBs live inside package `PPR:19-20` | R-PKG-001 rules.md | |
| 8a | Runtime module/orchestrator code uses `IPackageAccess` | merge | same as PR:15 | R-PKG-003 | |
| 8b | `IArtefactStore`/`IStateStore` are internals, not alternate seams | correct | they are `internal` + IVT to FileSystem only (`IAS:28`, `IVT:6`) | S-PKG-001 Forbidden + R-PKG-003 | |
| 8c | No direct filesystem access in module code | keep | no `File.`/`Directory.` I/O in modules; only SQLite dir creation in stores (`SqliteIdMapStore.cs:54-55`) | R-PKG-003 (folded) | |
| 12 | Canonical caller boundary is `IPackageAccess` | merge | `IPA:15` | S-PKG-001 | |
| 13 | Module-owned addressing is `IPackageContentAddress` | merge | `IPackageContentAddress.cs:6` | S-PKG-001 Surface | |
| 14 | Typed vocabulary fixed to 6 names | correct | list omits `PackageIndexContext`, payload types, `PackageMetaResult` (`IPA:40-55`) | S-PKG-001 Surface | |
| 15 | Runtime callers MUST use IPackageAccess; no routing over stores/raw strings | keep | `PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis`; build: internal visibility | R-PKG-003 | |
| 16 | Address supplies only relative suffix; prefixes/meta/log routing package-owned | keep | `PPR:87-139` (rejects module prefix, absolute, `..`); `PackagePathRouterTests.ResolveContentPath_EscapingAddress_ThrowsValidationException` | R-PKG-004 | |
| 17 | Caller boundary has no delete | correct | `IPA:83 ResetMetaAsync` exists; ADR-0025 | S-PKG-001/G3 | |
| 18 | Contract concrete; rename/widen/bypass needs ADR | correct | surface already widened (finding 1) without ADR listing; product decision kept as Forbidden | S-PKG-001 Forbidden | |
| 19 | package-manager.md is frozen mirror, don't edit | drop | process rule; file deleted by ruling Q11 | — | |
| 23 | Paths deterministic, no random components | keep | `WEO:1039-1044`; router is pure (`PPR`) | R-PKG-008 | |
| 24 | Follow names in docs/package-format-reference.md; summaries stay consistent | drop | doc-sync process rule → `docs-check`; layout moves to S-PKG-003 | — | |
| 25 | WorkItems `yyyy-MM-dd/<ticks>-<id>-<rev>/` | correct | add D20 padding (`WEO:1042`) | R-PKG-009 | |
| 29 | No path over 260 chars | correct | code supports long paths (`FSAS:27-33`, finding 12) | open question Q-PKG-1 | |
| 30 | No special chars beyond all-filesystem set | keep | route segments reject `/` (`PPR:146`); no automated charset check | R-PKG-019 (review) | |
| 34 | Binaries streamed through boundary; no buffering | keep | `IPA:66 PersistContentStreamAsync` → `WriteStreamAsync` (`APA:256`); `RequestContentBinaryAsync` returns lazy stream (`IAS:83`) | R-PKG-012 | |
| 38 | State only in root/org/project `.migration/` + runs | keep | `PPR:13-40,188-203` | R-PKG-002 | |
| 39 | No external DB/service as resume authority | merge | duplicate of PR:7 | R-PKG-001 | |
| 40 | Runs folder audit-only; precedence project→org→package | keep | `CKS:236-271`; no reader uses `RunsRoot` paths | R-PKG-005 + R-PKG-006 | |
| 41 | Log filenames fixed progress/diagnostics.ndjson | keep | `PPR:251-260`; `PackagePathRouterTests.ResolveLogPath_Progress_UsesRunLogsFolder` | R-PKG-013 | |
| 45 | Attachments in `attachments/` sub-folder beside revision | correct | colocated, no sub-folder (finding 8) | R-PKG-010 | |
| 49 | `IArtefactStore.EnumerateAsync` lexicographic; no sort/ToList | correct | store is internal; caller-facing is `EnumerateContentAsync` (`APA:100-109`) streaming | R-PKG-011 | |
| 55 | Reject: new caller-facing abstraction | merge | | S-PKG-001 Forbidden | |
| 56 | Reject: rename vocabulary without ADR | merge | | S-PKG-001 Forbidden | |
| 57 | Reject: runtime chooses between stores | merge | compiler now prevents (`IVT:6`) | R-PKG-003 | |
| 58 | Reject: build package-root paths in runtime code | merge | | R-PKG-004 | |
| 59 | Reject: runs copies as authority | drop | duplicate of PR:40, carried by R-PKG-005 | — | |
| 60 | Reject: change log filenames w/o ADR+docs | drop | doc-sync is process; filename fixed by R-PKG-013 | — | |
| 61 | Reject: edit package-manager.md | drop | process; file deleted (Q11) | — | |

(The two other "merge" counts are 8a and 12/13 above.)

### PBC package-boundary-contract.md

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 5-15 | Surface list incl. `PackagePathRouter` | correct | router is `internal` (`PPR:11`), not surface; index/payload/result types missing | S-PKG-001 Surface |
| 19 | Runtime callers use IPackageAccess | merge | | R-PKG-003 |
| 20 | Address supplies only relative suffix | merge | | R-PKG-004 |
| 21 | Prefixes and meta/log routing boundary-owned | keep | `PPR` | S-PKG-001/G1 |
| 22 | Authoritative = root + project `.migration/` | correct | org scope missing (`PPR:188-203`) | R-PKG-002 |
| 23 | Runs audit-only | merge | | R-PKG-005 |
| 24 | Log streams append-only to two files | keep | `APA:335-352` uses `AppendAsync` | R-PKG-013 |
| 25 | Delete outside caller boundary | correct | ResetMetaAsync (finding 2) | S-PKG-001/G3 |
| 29-31 | Governance: Class C, consent policy, no bypass | drop | process → speckit workflow | — |
| 35-40 | Integration points list | drop | narrative; consumers listed in S-PKG-001 | — |

(Governance counts as 3 drops; integration list 1.)

### PPC package-persistence-contract.md

| Line | Statement | Verdict | Evidence | Target | Work item |
| --- | --- | --- | --- | --- | --- |
| 7-14 | Surface: stores, factory, loader incl. `AzureBlobArtefactStore` | correct | all `internal` (finding 3); AzureBlob class absent (finding 11) | S-PKG-001 Forbidden (internals) | |
| 18 | Persist only via abstractions | merge | | R-PKG-003 | |
| 19 | Persistence covers config, plan, cursors, logs | correct | also phase, markers, prepare report/probe, readiness, errors, native DBs, lock (`PackageMetaKind.cs`, `PPR:13-27`) | S-PKG-003 | |
| 20 | Store swaps need no module/orchestrator change | keep | modules depend on `Abstractions.Storage` only; ADR-0022 | R-PKG-020 | |
| 22-36 | Sequence diagram | change the code | diagram fine; but the named Azure Blob store is an empty project | — | W-PKG-3 |

### CPT checkpoint-phase-tracking-contract.md

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 5-12 | Surface: Checkpointing/PhaseTracking services + factories | keep | `ICheckpointingService.cs:10`, `IPhaseTrackingService.cs:13` | S-PKG-002 |
| 16 | Persist action/module cursor records | merge | | R-PKG-007 |
| 17 | Phase record `job.phase.json` at root | correct | `.migration/Checkpoints/job.phase.json` (`PPR:16`) | R-PKG-017 |
| 18 | Force-fresh resets phase/cursors, preserves mapping | correct | also deletes plan + inventory marker (`JAW:540-571`); id map kept (`ImportCursorResumeDslTests.ImportAsync_ForceFresh_DeletesCursorButPreservesIdMap`) | R-PKG-015 |
| 22-38 | Diagram: services write via `IStateStore` | correct | they go through `IPackageAccess` (`CKS:65,88`; `PhaseTrackingServiceTests.WritePhaseRecordAsync_WithPackageBoundary_PersistsViaMetaRouting`) | S-PKG-002 |

### PFS package-format-summary.md

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 7 | Root `.migration/` authoritative package-wide | merge | | R-PKG-002 |
| 8 | Project `.migration/` project cursors | merge | | R-PKG-002 |
| 9 | Runs audit/logs only | merge | | R-PKG-005 |
| 10 | Cursor keys action-qualified | keep | `PPR:36-37` | R-PKG-007 |
| 14-43 | Top-level layout tree | correct | phase file, `inventory.complete.json` only (no `*.complete.json`), prepare-report/probe, errors, Readiness, agent.lock, runs/audit/ (finding 5), org `.migration/`, module folders | S-PKG-003 |
| 49 | migration-config.json resolved config | keep | `PPR:18`; ADR-0008 | S-PKG-003 |
| 50 | manifest.json: version, modules, timestamps | correct | only `schemaVersion` checked; no writer (finding 10) | S-PKG-003 + W-PKG-1 |
| 51 | Project cursor file | merge | | R-PKG-007 |
| 52 | progress.ndjson | merge | | R-PKG-013 |
| 53 | diagnostics.ndjson | merge | | R-PKG-013 |
| 54 | runs/<runId>/job.json audit copy of job | keep | `PPR:34,222` | S-PKG-003 |
| 55 | `Identities/mapping.json` operator-editable | correct | path is `<org>/<project>/Identities/mapping.json` (`IdentitiesOrchestrator.cs:332`) | S-PKG-003 |
| 59-66 | WorkItems tree with `attachments/` | correct | no sub-folder (finding 8) | R-PKG-010 |
| 68 | Folders lexicographically chronological | keep | `WEO:1039-1044` | R-PKG-009 |
| 69 | Attachments beside revision | keep | finding 8 | R-PKG-010 |
| 70 | Each revision folder is one cursor position | keep | `CursorEntry.LastProcessed` = folder (`CursorEntry.cs`) | R-PKG-016 |
| 74 | Folder names deterministic | merge | | R-PKG-008 |
| 75 | No random IDs/timestamps in paths | correct | run folder is a timestamp (`ActivePackageState.cs:64`); rule holds outside `runs/` | R-PKG-008 |
| 76 | WI folders sort chronologically | merge | | R-PKG-009 |
| 77 | Run folders `yyyyMMdd-HHmmss`, audit-only | correct | true (`ActivePackageState.cs:64`) — kept as layout fact, audit-only part merges | S-PKG-003 |
| 3 | Pointer to docs | drop | navigation text | — |

### PM package-manager.md

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 3 | Frozen mirror; links | drop | Q11 | — |
| 7-11 | Package manager is boundary above primitives; typed contexts | merge | | S-PKG-001 |
| 13 | Why file exists | drop | meta-narrative | — |
| 17-23 | Boundary centralises routing, audit, log routing | merge | | S-PKG-001 Why |
| 27-41 | Vocabulary list (11 names) | correct | add `PackageIndexContext`, `PackageMetaResult`, `RelativePathAddress` | S-PKG-001 Surface |
| 41 | Names not subject to renaming | merge | | S-PKG-001 Forbidden |
| 45-58 | 10 verbs, small surface | correct | 16 members (finding 1) | S-PKG-001 Surface |
| 58 | Delete not part of boundary | correct | ResetMetaAsync | S-PKG-001/G3 |
| 62-72 | Boundary owns org/project/module root/meta/log routing | merge | | S-PKG-001/G1 |
| 76 | Callers don't construct root paths | merge | | R-PKG-004 |
| 77 | Modules don't invent manifest/cursor/log locations | merge | | R-PKG-004 |
| 78 | manifest.json routed without module address | keep | `PackageIndexContext("manifest.json", ...)` (`PackageValidator.cs:138`, `PPR:56-85`) | S-PKG-001/G4 |
| 86 | Content: module data via `PackageContentContext` + address | correct | Module + Org + Project are mandatory for content (`PPR:107-121`); non-module files use Index | S-PKG-001/G4 |
| 90 | Metadata kinds list | merge | `PackageMetaKind.cs` | S-PKG-001 Surface |
| 92 | RelatedToRun mirrors after authoritative write | keep | `APA:274-280`; `PackageMetaRoutingTests.PersistMetaAsync_RelatedToRunTrue_WritesAuthoritativeAndRunAuditCopies` | B-PKG-001 |
| 96-101 | Logs append-only, two streams | merge | | R-PKG-013 |
| 105-111 | Three-scope model | correct | four scopes incl. org | R-PKG-002 |
| 111 | Run job/plan/config/logs are traceability only | merge | | R-PKG-005 |
| 115-121 | "Stable facts" (7 repeats) | merge | each duplicates above | (counted 1) |
| 125-130 | Primitives beneath boundary incl. "legacy layout fallback reads" | drop | no legacy fallback reads (finding 6) | — |
| 134-142 | Runtime adoption list ("already used") | drop | history/narrative | — |
| 146 | Intent of file | drop | meta | — |
| 148-155 | Read next | drop | navigation | — |

### MPC migration-package-concept.md

| Line | Statement | Verdict | Evidence | Target | Work item |
| --- | --- | --- | --- | --- | --- |
| 11 | Package root = `Package.WorkingDirectory`; artefacts under `<org>/<project>/`; org folder = last URL segment | keep | `CKS:307-` resolves org folder from endpoint URL; content needs org+project (`PPR:116-121`) | Lexicon "Package root" + R-PKG-004 | |
| 12 | Four state scopes | keep | `PPR:188-203` | R-PKG-002 | |
| 13a | Cursor files action-qualified | merge | | R-PKG-007 | |
| 13b | Precedence project→org→package (→ legacy root) | correct | no legacy probe (finding 6) | R-PKG-006 | |
| 13c | Writes target most-specific scope | merge | `CKS:273-288` | R-PKG-006 | |
| 14 | WI layout canonical, comments `-c<commentId>`, stream import w/o index; images beside | correct | add D20; comment format confirmed `WorkItemRevisionFolderParser.cs:11` | R-PKG-009 | |
| 15 | manifest.json fields list | change the code | no writer; validator needs only `schemaVersion` (finding 10) | S-PKG-003 | W-PKG-1 |
| 16a | Run logs append-only NDJSON via AppendLogAsync | merge | | R-PKG-013 | |
| 16b | Logs are durable record; CP ring buffer ephemeral | correct | CP fact, not PKG; ADR-0006/0020 | hand to CP reconcile | |

### CS checkpointing-summary.md

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 17 | Resume state package-backed | merge | | R-PKG-001 |
| 18 | Root stores package-wide markers | merge | | R-PKG-002 |
| 19 | Org stores org cursors | merge | | R-PKG-002 |
| 20 | Project stores project cursors | merge | | R-PKG-002 |
| 21 | Runs audit-only | merge | | R-PKG-005 |
| 22 | Read precedence | merge | | R-PKG-006 |
| 26-29 | Three cursor locations | keep | `PPR:36-37,188-203` | R-PKG-007 |
| 31-38 | Cursor shape lastProcessed/stage/updatedAt | correct | also `workItemsProcessed`, `revisionsProcessed`, `lastWorkItemId`, `totalWorkItems` (`CursorEntry.cs`) | S-PKG-002 Surface |
| 40-45 | Five stage values | correct | six, `AppliedComments` (finding 9) | R-PKG-016 |
| 49 | Enumeration lexicographic forward-only | merge | | R-PKG-011 |
| 50 | Skip entries <= lastProcessed | keep | `ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageAppliedComments_Skips` | R-PKG-016 |
| 51 | Not Completed → resume same folder next stage | keep | `ImportCursorResumeDslTests.ImportAsync_MidFolderCursor_SkipsCompletedStagesWhenResumedAfterAppliedFields` | B-PKG-003 |
| 52 | Write cursor after each stage boundary | keep | `WorkItemRevisionStagePipeline.cs:26-27` | R-PKG-016 |
| 56 | Export marks folder Completed | merge | `CursorEntry` default Completed | R-PKG-016 |
| 57 | Import staged replay | merge | | R-PKG-016 |
| 58 | Force-fresh resets cursor + phase, keeps id map | merge | | R-PKG-015 |
| 62-63 | Phase record at `/.migration/job.phase.json` | correct | `Checkpoints/` (finding 4) | R-PKG-017 |
| 65 | Phase flags skip completed phases | keep | `JAW:638-640`, `JobPhaseRecord.cs:10-12` | R-PKG-017 |
| 69-70 | Continuation token + fingerprint; mismatch rejects | keep | `ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_FingerprintMismatch_ReturnsRejected` | R-PKG-018 + B-PKG-004 |

### WFS workitems-format-summary.md

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 16-27 | Layout with optional comment.json, binaries, images | merge | | R-PKG-009 / R-PKG-010 |
| 31 | Date + ticks preserve order | merge | | R-PKG-009 |
| 32 | Import processes in lexicographic order | keep | `StreamingImportReplayTests.ImportAsync_ProcessesEachRevision_InLexicographicFolderOrder`; out-of-order throws `WorkItemOrchestratorFilterTests.ImportAsync_WhenFoldersAreNotLexicographicallyAscending_ThrowsInvalidOperationException` | B-PKG-002 |
| 33 | No global in-memory sort | merge | | R-PKG-011 (cites R-CON stream rule) |
| 37 | revision.json contents | merge | MOD format detail | MOD reconcile |
| 39 | No global attachments root | keep | finding 8 | R-PKG-010 |
| 43-45 | Comment folders, multiple per comment, deleted-comment config | merge | MOD | MOD reconcile |
| 49 | Inline comment capture non-fatal | merge | MOD | MOD reconcile |
| 53-56 | Rule of thumb: update guardrails/docs/summary | drop | process (docs-check) | — |
| 5-12 | Pointers | drop | navigation | — |

### SC seam-catalog.yaml (package)

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 4 | Owner `IPackageAccess` | merge | | S-PKG-001 |
| 5-7 | Policy layers: module wrappers, orchestrator sequencing | correct | reword as Consumers | S-PKG-001 Consumers |
| 8-9 | Prohibited: ad-hoc path logic | merge | | S-PKG-001 Forbidden |

### SF surface-catalog.yaml (package_access)

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 4-5 | Concern/surface | merge | | S-PKG-001 |
| 6-8 | Owners: MigrationAgent runtime, Infrastructure.Agent boundary | correct | implementation is `Infrastructure.Storage.FileSystem/ActivePackageAccess.cs:25`; abstraction in `Abstractions.Storage` | S-PKG-001 Owner |
| 9-13 | Allowed callers | merge | | S-PKG-001 Consumers |
| 15 | Forbidden: routing over stores | merge | | R-PKG-003 |
| 16 | Forbidden: raw filesystem writes | merge | | R-PKG-003 |

### Work items ("change the code" and code-side fixes found)

- **W-PKG-1:** `manifest.json` is required by `PackageValidator` (`PackageValidator.cs:65-88`), but no export path writes it. Either write a project manifest at export (fields to be decided by Martin), or drop the validator check. Needs a failing test first.
- **W-PKG-2:** Stale comments: `SqliteWorkItemProgressStore.cs` remarks say modules use `IArtefactStore`; `IAS:12` names `AzureBlobArtefactStore`. Correct both to `IPackageAccess` and existing classes.
- **W-PKG-3:** `Infrastructure.Storage.AzureBlob` is an empty project. Implement an Azure Blob store behind `IPackageStoreFactory`, or delete the project. The constitution's no-stubs rule (R-CON for "three connectors fully implemented") does not cover stores, so Martin must say which.
- **W-PKG-4:** `PackageRuntimeBoundaryEnforcementTests` guards a hand-kept list of 19 files with a regex. The `internal` visibility (`IVT:6`) already enforces most of R-PKG-003. Either derive the list from the agent projects or retire the test in favour of `build:`. The rule's other half (no raw package-relative paths in flow code) has no check.
- **W-PKG-5:** Build a check for R-PKG-011 (no `ToList`/`ToArray`/`OrderBy` on `Enumerate*Async`), for example a Roslyn analyser. Today it is `review` only.

## 3. Proposed entries

### docs/specs/package/contracts.md

```markdown
---
kind: contracts
system: package
prefix: PKG
---

### S-PKG-001: Package access

The one caller-facing way for runtime code to read and write the package; it routes typed intents to the persistence stores beneath it.

- **Owner:** system:package, `src/DevOpsMigrationPlatform.Abstractions.Storage/IPackageAccess.cs`
- **Consumers:** system:agent (modules, orchestrators, workers, checkpointing, phase tracking, package-backed logging), system:modules
- **Kind:** in-process interface
- **Surface:** `IPackageAccess`, `IPackageContentAddress`, `RelativePathAddress`, `PackageContentContext`, `PackageMetaContext`, `PackageLogContext`, `PackageIndexContext`, `PackageContentKind`, `PackageMetaKind`, `PackageLogStream`, `PackagePayload`, `PackageMetaPayload`, `PackageLogPayload`, `PackageMetaResult`
- **Guarantees:**
  1. The boundary owns organisation, project, module-root, metadata and run-log routing; callers supply only a module-owned relative suffix.
  2. A metadata write with `RelatedToRun` writes the authoritative copy first, then the run audit copy.
  3. `ResetMetaAsync` is the only removal verb, and it removes metadata only; it never leaks `System.IO` exceptions (ADR-0025).
  4. Module content requires Organisation, Project and Module; non-module files at package, org or project level use the Index verbs with a bare file name.
  5. Run logs are append-only.
- **Forbidden:** a second caller-facing package abstraction; renaming or widening this surface without an ADR; package-root paths built in runtime flow code.
- **Checked by:** `test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis`, `test:PackageMetaRoutingTests.PersistMetaAsync_RelatedToRunTrue_WritesAuthoritativeAndRunAuditCopies`, `test:PackageMetaResetErrorContractTests.ResetMetaAsync_MissingMeta_DoesNotThrowFileSystemException`, `test:PackagePathRouterTests.ResolveIndexPath_PathInFileName_ThrowsValidationException`
- **Source:** ADR-0016, ADR-0025, ADR-0022

### S-PKG-002: Checkpoint and phase tracking

The services that read and write resume cursors, continuation tokens and the migrate phase record, all through S-PKG-001.

- **Owner:** system:package, `src/DevOpsMigrationPlatform.Abstractions.Agent/Checkpointing/ICheckpointingService.cs`
- **Consumers:** system:agent (job workers, export and import orchestrators)
- **Kind:** in-process interface
- **Surface:** `ICheckpointingService`, `IPhaseTrackingService`, `CursorEntry`, `CursorStage`, `JobPhaseRecord`, `BatchContinuationToken`
- **Guarantees:**
  1. A cursor holds `lastProcessed`, `stage`, `updatedAt` and work-item counters.
  2. Cursor reads try project, then org, then package scope; writes go to the most specific resolved scope.
  3. No legacy root checkpoint location is read.
- **Forbidden:** cursor or phase I/O that bypasses `IPackageAccess`.
- **Checked by:** `test:CheckpointingServiceTests.ReadCursorAsync_WhenActionQualifiedKeyIsMissing_DoesNotProbeLegacyRootKeys`, `test:LegacyCheckpointPrecedenceTests.ReadCursorAsync_ProjectScopedPrecedesLegacyRoot`, `test:PhaseTrackingServiceTests.WritePhaseRecordAsync_WithPackageBoundary_PersistsViaMetaRouting`
- **Source:** ADR-0003, ADR-0010, ADR-0019

### S-PKG-003: Package layout

The on-disk folder format that export writes and import reads.

- **Owner:** system:package, `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/PackagePathRouter.cs`
- **Consumers:** system:agent, system:modules, system:cli (read-only)
- **Kind:** file-format
- **Surface:** root `.migration/` (`migration-config.json`, `plan.json`, `inventory.complete.json`, `prepare-report.json`, `prepare-probe.json`, `job.json`, `errors.json`, `Readiness/`, `Checkpoints/` with `job.phase.json`, `idmap.db`, `export_progress.db`, `agent.lock`); `runs/<yyyyMMdd-HHmmss>/` (`job.json`, `config.json`, `audit/`, `logs/`); `<org>/.migration/`; `<org>/<project>/` (`manifest.json`, `.migration/`, one folder per module such as `WorkItems/`, `Identities/mapping.json`)
- **Guarantees:**
  1. Every path above is produced only by `PackagePathRouter`.
  2. `manifest.json` declares a supported `schemaVersion`.
- **Forbidden:** state files outside the locations named in R-PKG-002.
- **Checked by:** `test:PackagePathRouterTests.ResolveMetaPath_MigrationConfig_UsesAuthoritativePath`, `test:PackagePathRouterTests.ResolveLogPath_Progress_UsesRunLogsFolder`
- **Source:** ADR-0002, ADR-0008, ADR-0016
```

### docs/specs/package/rules.md

```markdown
---
kind: rules
system: package
prefix: PKG
---

### R-PKG-001: The package is the only authority for migration state

All resume, phase and mapping state is read from the package; memory, databases outside the package and services are never the authoritative store.

- **Why:** a package that carries its own state can be moved, zipped and resumed anywhere.
- **Applies to:** system:package, system:agent
- **Checked by:** review
- **Source:** ADR-0002, ADR-0003

### R-PKG-002: State lives only in the four .migration scopes

Migration state is stored only in root `.migration/`, `<org>/.migration/`, `<org>/<project>/.migration/` and `.migration/runs/<runId>/`.

- **Why:** fixed state locations keep resume deterministic and inspectable.
- **Applies to:** system:package
- **Checked by:** `test:PackagePathRouterTests.ResolveMetaPath_MigrationConfig_UsesAuthoritativePath`
- **Source:** ADR-0003
- **See:** S-PKG-003

### R-PKG-003: Runtime code reaches the package only through IPackageAccess

Modules, orchestrators, workers, checkpointing and package-backed logging read and write the package through `IPackageAccess`, never through store types or `System.IO`.

- **Why:** one boundary keeps package routing deterministic and resumable.
- **Applies to:** system:agent, system:modules
- **Checked by:** `build:IArtefactStore and IStateStore are internal to Abstractions.Storage`, `test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis`
- **Source:** ADR-0016
- **See:** S-PKG-001

### R-PKG-004: Callers address content by module-relative suffix only

Runtime code names the module, organisation and project on the context and supplies only the path beneath the module root; the address is relative and never escapes that root.

- **Why:** package prefixes change in one place, the router.
- **Applies to:** system:agent, system:modules
- **Checked by:** `test:PackagePathRouterTests.ResolveContentPath_EscapingAddress_ThrowsValidationException`, `test:PackagePathRouterTests.ResolveContentPath_AbsoluteAddress_ThrowsValidationException`
- **Source:** ADR-0016
- **See:** S-PKG-001/G1

### R-PKG-005: Run folders are audit only

Files under `.migration/runs/<runId>/` are never read to resume, gate a phase or drive orchestration.

- **Why:** one run's copies must not override package-wide progress.
- **Applies to:** system:agent
- **Checked by:** review
- **Source:** ADR-0016
- **See:** R-PKG-006

### R-PKG-006: Resume reads project, then org, then package scope

Cursor and continuation reads try project scope, then org scope, then package scope, and writes go to the most specific scope that resolves.

- **Why:** a project resumes from its own progress before shared progress.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Checkpointing/**`
- **Checked by:** `test:LegacyCheckpointPrecedenceTests.ReadCursorAsync_ProjectScopedPrecedesLegacyRoot`, `test:CheckpointingServiceTests.ReadCursorAsync_WhenActionQualifiedKeyIsMissing_DoesNotProbeLegacyRootKeys`
- **Source:** ADR-0003
- **See:** S-PKG-002/G2

### R-PKG-007: Cursor files are action-qualified

Each cursor is `<scope>/.migration/<action>.<module>.cursor.json`, lower case, so inventory, export and import never share a cursor.

- **Why:** each action resumes independently.
- **Applies to:** system:package
- **Checked by:** `test:CheckpointingServiceTests.WriteCursorAsync_WhenActionQualified_WritesProjectScopedKey`
- **Source:** ADR-0003

### R-PKG-008: Package paths are deterministic

Outside `.migration/runs/`, every path is derived only from source data, with no random or clock-derived components.

- **Why:** re-running export yields the same package and the same resume positions.
- **Applies to:** system:package, system:modules
- **Checked by:** review
- **Source:** ADR-0002

### R-PKG-009: Work item folders sort chronologically

Revisions are written to `WorkItems/yyyy-MM-dd/<ticks:D20>-<workItemId>-<revisionIndex>/` and comments to `<ticks:D20>-<workItemId>-c<commentId>/`, so ordinal order is chronological order.

- **Why:** import streams in order with no global index.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Export/**`
- **Checked by:** review
- **Source:** ADR-0003, ADR-0019
- **See:** B-PKG-002

### R-PKG-010: Attachments sit in their revision folder

Attachment binaries and embedded images are written in the revision or comment folder that references them; there is no global attachments folder.

- **Why:** each folder replays on its own.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** ADR-0019

### R-PKG-011: Package enumeration streams in ordinal order

Package listings arrive in ordinal order, one item at a time, and callers consume them with `await foreach`.

- **Why:** unbounded packages never load into memory.
- **Applies to:** system:agent, system:modules
- **Checked by:** `test:FileSystemArtefactStoreTests.EnumerateAsync_FilesInSiblingDirectories_ReturnedInLexicographicOrder`
- **Forbidden:** `ToList`, `ToArray` or `OrderBy` on an `Enumerate*Async` result.
- **Source:** ADR-0003
- **See:** R-CON stream rule (ID set by the constitution merge)

### R-PKG-012: Binaries stream through the boundary

Attachment and image binaries are written with `PersistContentStreamAsync` and read with `RequestContentBinaryAsync`, never buffered whole in memory.

- **Why:** attachments can exceed memory.
- **Applies to:** system:agent, system:modules
- **Checked by:** review
- **Source:** ADR-0016

### R-PKG-013: Run logs are two append-only streams

`AppendLogAsync` writes only to `.migration/runs/<runId>/logs/progress.ndjson` and `.migration/runs/<runId>/logs/diagnostics.ndjson`.

- **Why:** the package log is the durable audit record.
- **Applies to:** system:package
- **Checked by:** `test:PackagePathRouterTests.ResolveLogPath_Progress_UsesRunLogsFolder`
- **Source:** ADR-0006, ADR-0016

### R-PKG-015: Force-fresh resets progress and keeps mappings

A force-fresh run deletes the job's cursors, the phase record, the inventory marker and the plan, and keeps `idmap.db`.

- **Why:** a fresh run must not duplicate items already created on the target.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/JobAgentWorker.cs`
- **Checked by:** `test:ImportCursorResumeDslTests.ImportAsync_ForceFresh_DeletesCursorButPreservesIdMap`, `test:JobAgentWorkerDispatchTests.OnJobAsync_ForceFresh_DeletesInventoryCompletionMarker`
- **Source:** ADR-0003

### R-PKG-016: Import resumes at the next stage of the cursor folder

Import skips folders before `lastProcessed`, skips that folder if its stage is `Completed`, and otherwise resumes it at the next stage in `CreatedOrUpdated`, `AppliedFields`, `AppliedLinks`, `UploadedAttachments`, `AppliedComments`, `Completed`; the cursor is written after each stage.

- **Why:** an interrupted import never repeats a finished stage.
- **Applies to:** system:modules
- **Checked by:** `test:ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageUploadedAttachments_ResumesAtAppliedComments`
- **Source:** ADR-0019
- **See:** B-PKG-003

### R-PKG-017: Migrate skips phases its phase record marks complete

A migrate job reads `.migration/Checkpoints/job.phase.json` and skips export, prepare or import where `exportCompleted`, `prepareCompleted` or `importCompleted` is true.

- **Why:** re-running a migrate job resumes at the unfinished phase.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/JobAgentWorker.cs`
- **Checked by:** `test:PhaseTrackingServiceTests.ReadPhaseRecordAsync_WithPackageBoundary_ReadsViaMetaRouting`
- **Source:** ADR-0010

### R-PKG-018: A changed query rejects continuation resume

A saved continuation token carries a query fingerprint, and resume is rejected when the current query's fingerprint differs.

- **Why:** paging must not resume against a different result set.
- **Applies to:** system:connectors, system:agent
- **Checked by:** `test:ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_FingerprintMismatch_ReturnsRejected`
- **Source:** ADR-0003

### R-PKG-019: Path segments use portable characters

Every path segment uses only characters valid on Windows, Linux and macOS file systems and in zip archives.

- **Why:** a package moves between machines and archives.
- **Applies to:** system:package, system:modules
- **Checked by:** review
- **Source:** ADR-0002

### R-PKG-020: Storage selection never reaches module code

Modules and orchestrators depend only on `Abstractions.Storage`; the host composition root picks the store.

- **Why:** a new store needs no module change.
- **Applies to:** system:modules, system:agent
- **Checked by:** build: project references (ADR-0007)
- **Source:** ADR-0022
```

(R-PKG-014 is not used: PR:18 merged into S-PKG-001 Forbidden. Record it in `retired.md` only if the number was ever published; it was not, so it stays free.)

### docs/specs/package/behaviour.md

```markdown
---
kind: behaviour
system: package
prefix: PKG
---

### B-PKG-001: Run-related metadata is mirrored after the authoritative write

Persisting metadata with `RelatedToRun` writes the authoritative path, then the run audit path; without it only the authoritative path is written.

- **Proven by:** `test:PackageMetaRoutingTests.PersistMetaAsync_RelatedToRunTrue_WritesAuthoritativeAndRunAuditCopies`, `test:PackageMetaRoutingTests.PersistMetaAsync_RelatedToRunFalse_WritesOnlyAuthoritativeCopy`
- **Seams:** S-PKG-001/G2
- **Rules:** R-PKG-005

### B-PKG-002: Import replays work item folders in ordinal order

Import processes each revision folder in lexicographic order and fails if folders arrive out of order.

- **Proven by:** `test:StreamingImportReplayTests.ImportAsync_ProcessesEachRevision_InLexicographicFolderOrder`, `test:WorkItemOrchestratorFilterTests.ImportAsync_WhenFoldersAreNotLexicographicallyAscending_ThrowsInvalidOperationException`
- **Seams:** S-PKG-003
- **Rules:** R-PKG-009, R-PKG-011

### B-PKG-003: Import resumes mid-folder after the last finished stage

An import interrupted after `AppliedFields` resumes the same folder without repeating finished stages.

- **Proven by:** `test:ImportCursorResumeDslTests.ImportAsync_MidFolderCursor_SkipsCompletedStagesWhenResumedAfterAppliedFields`
- **Seams:** S-PKG-002
- **Rules:** R-PKG-016

### B-PKG-004: Fingerprint mismatch rejects resume

A resume whose saved query fingerprint differs from the current one is rejected and reports both fingerprints.

- **Proven by:** `test:ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_FingerprintMismatch_ReturnsRejected`, `test:ResumableBatchingContractTests.ResumeDecision_Rejected_CarriesFingerprints`
- **Rules:** R-PKG-018
```

### docs/specs/lexicon.md (package terms)

```markdown
- **Package:** the filesystem folder that export writes and import reads; the source of truth.
  - **Not:** artefact store, archive, bundle.
  - **In code:** `IPackageAccess`, `.migration/`
- **Package root:** the configured `Package.WorkingDirectory`; project content sits under `<org>/<project>/`, where the org folder is the last segment of the source URL.
  - **In code:** `ActivePackageState`
- **Scope:** one of package (root `.migration/`), org, project or run, the four places state lives.
  - **In code:** `PackageMetaContext.Organisation`, `PackageMetaContext.Project`
- **Cursor:** the saved position of one action and module: last processed folder and stage.
  - **Not:** checkpoint file, bookmark.
  - **In code:** `CursorEntry`, `CursorStage`
- **Run audit folder:** `.migration/runs/<runId>/`, holding copies and logs for one run; never resume state.
  - **In code:** `PackageMetaContext.RelatedToRun`
- **Module-owned suffix:** the relative path beneath a module root that a caller supplies.
  - **In code:** `IPackageContentAddress.RelativePath`
```

## 4. Merge clusters and open questions

### Merge clusters

| Surviving ID | Merged statements |
| --- | --- |
| S-PKG-001 | PR:12,13,14,17,18,55,56; PBC:5-15,21,25; PM:7-11,17-23,27-41,45-58,62-72,78,86,90; SC:4-9; SF:4-13; PPC:7-14 (internals as Forbidden) |
| R-PKG-001 | PR:7,39; CS:17 |
| R-PKG-002 | PR:38; PBC:22; PFS:7-8; MPC:12; PM:105-111; CS:18-20 |
| R-PKG-003 | PR:8,15,57; PBC:19; PPC:18; SF:15-16 |
| R-PKG-004 | PR:16,58; PBC:20; PM:76-77 |
| R-PKG-005 | PR:40,59; PBC:23; PFS:9; PM:111; CS:21 |
| R-PKG-006 | PR:40 (precedence); MPC:13b-c; CS:22 |
| R-PKG-007 | PFS:10,51; CPT:16; MPC:13a; CS:26-29 |
| R-PKG-009 | PR:25; PFS:68,76; MPC:14; WFS:16-27,31 |
| R-PKG-010 | PR:45; PFS:59-66,69; WFS:39 |
| R-PKG-011 | PR:49; CS:49; WFS:33; also the constitution stream rule (cite, do not restate) |
| R-PKG-013 | PR:41; PBC:24; PFS:52-53; PM:96-101; MPC:16a |
| R-PKG-016 | CS:40-45,50-52,56-57; PFS:70 |
| R-PKG-017 | CPT:17; CS:62-65 |

### Open questions for Martin

1. **Q-PKG-1, path length:** PR:29 caps paths at 260 characters, but the code deliberately supports longer paths (`FSAS:27-33`, `ActivePackageAccessLongPathTests`). Should the rule be dropped, or kept as "relative path inside the package at most N characters, for zip portability" with a new check? Drafted as neither; R-PKG-019 covers characters only.
2. **Q-PKG-2, manifest.json (W-PKG-1):** nothing writes it, but validation needs it. Should export write it, and with which fields? The `packageVersion`/`toolVersion`/`runId`/`configHash`/`source`/`includedTypes`/`schemaVersions` list exists only in docs.
3. **Q-PKG-3, Azure Blob store (W-PKG-3):** implement it or delete the empty project?
4. **Q-PKG-4, which system owns checkpointing?** The services sit in `Infrastructure.Agent`, which is likely system:agent in `systems.md`. I placed S-PKG-002 under package because it is package state. Keep it there, or move it to AGT with `Consumes: S-PKG-001`?
5. **Q-PKG-5, surface growth without an ADR:** `EnumerateAllAsync`, the Index verbs, `OpenNativeDatabaseAsync` and `AcquireLockAsync` were added outside the ADR-0016 list, which PR:18 forbids. Should ADR-0016 be amended to list them (S-PKG-001 assumes yes), or are some to be removed?
6. **Q-PKG-6, enforcement test (W-PKG-4):** keep the regex test, widen it, or let the `internal` visibility be the check?
7. **Format points the pilot settles:**
   - `build:` checks with no test name (R-PKG-003, R-PKG-020): is free text after `build:` acceptable?
   - A rule citing a constitution rule before its `R-CON` ID exists (R-PKG-011): use a placeholder until the merge?
   - Is a "Forbidden:" bullet on a rule (R-PKG-011) acceptable, or only on seams?
8. **Hand-offs:** MPC:16b (ring buffer) goes to the CP reconcile; WFS:37,43-49 go to MOD.
