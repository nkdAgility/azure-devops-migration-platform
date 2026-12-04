---
kind: rules
system: package
prefix: PKG
---

# Package rules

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
- **See:** S-PKG-002

### R-PKG-003: Runtime code reaches the package only through IPackageAccess

Modules, orchestrators, workers, checkpointing and package-backed logging read and write the package through `IPackageAccess`, never through store types or `System.IO`.

- **Why:** one boundary keeps package routing deterministic and resumable.
- **Applies to:** system:agent
- **Checked by:** `build:DevOpsMigrationPlatform.Abstractions.Storage`, `test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis`
- **Source:** ADR-0016
- **See:** S-PKG-001

### R-PKG-004: Callers address content by module-relative suffix only

Runtime code names the module, organisation and project on the context and supplies only the path beneath the module root; a resolved path never escapes the package root.

- **Why:** package prefixes change in one place, the router, and no caller can write outside the package.
- **Applies to:** system:agent, system:package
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

### R-PKG-007: Cursor files are action-qualified

Each cursor is `<scope>/.migration/<action>.<module>.cursor.json`, lower case, so inventory, export and import never share a cursor.

- **Why:** each action resumes independently.
- **Applies to:** system:package
- **Checked by:** `test:CheckpointingServiceTests.WriteCursorAsync_WhenActionQualified_WritesProjectScopedKey`
- **Source:** ADR-0003

### R-PKG-008: Package paths are deterministic

Outside `.migration/runs/`, every path is derived only from source data, with no random or clock-derived components.

- **Why:** re-running export yields the same package and the same resume positions.
- **Applies to:** system:package, system:agent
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
- **Applies to:** system:agent
- **Checked by:** review
- **Source:** ADR-0019

### R-PKG-011: Package enumeration streams in ordinal order

Every store returns package listings in strict ascending ordinal order, one item at a time, and callers consume them with `await foreach`.

- **Why:** import relies on store order, and unbounded packages never load into memory.
- **Applies to:** system:package, system:agent
- **Checked by:** `test:FileSystemArtefactStoreTests.EnumerateAsync_FilesInSiblingDirectories_ReturnedInLexicographicOrder`
- **Forbidden:** `ToList`, `ToArray` or `OrderBy` on an `Enumerate*Async` result.
- **Source:** ADR-0003
- **See:** R-CON-004

### R-PKG-012: Binaries stream through the boundary

Attachment and image binaries are written with `PersistContentStreamAsync` and read with `RequestContentBinaryAsync`, never buffered whole in memory.

- **Why:** attachments can exceed memory.
- **Applies to:** system:package, system:agent
- **Checked by:** review
- **Source:** ADR-0016
- **See:** R-CON-004

### R-PKG-013: Run logs are two append-only streams

`AppendLogAsync` writes only to `.migration/runs/<runId>/logs/progress.ndjson` and `.migration/runs/<runId>/logs/diagnostics.ndjson`.

- **Why:** the package log is the durable audit record.
- **Applies to:** system:package
- **Checked by:** `test:PackagePathRouterTests.ResolveLogPath_Progress_UsesRunLogsFolder`
- **Source:** ADR-0006, ADR-0016

### R-PKG-014: Force-fresh resets progress and keeps mappings

A force-fresh run deletes the job's cursors, the phase record, the inventory marker and the plan, and keeps `idmap.db`.

- **Why:** a fresh run must not duplicate items already created on the target.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/JobAgentWorker.cs`
- **Checked by:** `test:ImportCursorResumeDslTests.ImportAsync_ForceFresh_DeletesCursorButPreservesIdMap`, `test:JobAgentWorkerDispatchTests.OnJobAsync_ForceFresh_DeletesInventoryCompletionMarker`
- **Source:** ADR-0003

### R-PKG-015: Import resumes at the next stage of the cursor folder

Import skips folders before `lastProcessed`, skips that folder if its stage is `Completed`, and otherwise resumes it at the next stage in `CreatedOrUpdated`, `AppliedFields`, `AppliedLinks`, `UploadedAttachments`, `AppliedComments`, `Completed`; the cursor is written after each stage.

- **Why:** an interrupted import never repeats a finished stage.
- **Applies to:** system:agent
- **Checked by:** `test:ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageUploadedAttachments_ResumesAtAppliedComments`
- **Source:** ADR-0019
- **See:** B-PKG-003

### R-PKG-016: Migrate skips phases its phase record marks complete

A migrate job reads `.migration/Checkpoints/job.phase.json` and skips export, prepare or import where `exportCompleted`, `prepareCompleted` or `importCompleted` is true.

- **Why:** re-running a migrate job resumes at the unfinished phase.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/JobAgentWorker.cs`
- **Checked by:** `test:PhaseTrackingServiceTests.ReadPhaseRecordAsync_WithPackageBoundary_ReadsViaMetaRouting`
- **Source:** ADR-0010

### R-PKG-017: A changed query rejects continuation resume

A saved continuation token carries a query fingerprint, and resume is rejected when the current query's fingerprint differs.

- **Why:** paging must not resume against a different result set.
- **Applies to:** system:connectors, system:agent
- **Checked by:** `test:ResumableBatchingCursorDslTests.EvaluateResumeDecisionAsync_FingerprintMismatch_ReturnsRejected`
- **Source:** ADR-0003
- **See:** B-PKG-004

### R-PKG-018: Path segments use portable characters

Every path segment uses only characters valid on Windows, Linux and macOS file systems and in zip archives.

- **Why:** a package moves between machines and archives.
- **Applies to:** system:package, system:agent
- **Checked by:** review
- **Source:** ADR-0002

### R-PKG-019: Storage selection never reaches module code

Modules and orchestrators depend only on `Abstractions.Storage`; the host composition root picks the store.

- **Why:** a new store needs no module change.
- **Applies to:** system:agent
- **Checked by:** `build:DevOpsMigrationPlatform.Infrastructure.Agent`
- **Source:** ADR-0007, ADR-0022

### R-PKG-020: Every store behaves the same behind the boundary

Every store honours every S-PKG-001 guarantee; a guarantee a store cannot honour is changed through an ADR, never left to diverge.

- **Why:** swapping a local store for a cloud one needs no module change.
- **Applies to:** system:package
- **Checked by:** review
- **Source:** ADR-0022
- **See:** S-PKG-001

### R-PKG-021: Each work item folder holds one record file

Each revision folder holds one `revision.json` with at least `workItemId`, `revisionIndex` and `changedDate`, and each comment folder holds one `comment.json`.

- **Why:** import replays each folder exactly once from its own file.
- **Applies to:** system:agent
- **Checked by:** review
- **Forbidden:** a combined per-work-item comments file.
- **Source:** ADR-0001, ADR-0019
- **See:** R-PKG-009
