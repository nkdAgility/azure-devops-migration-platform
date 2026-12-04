---
kind: architecture
system: package
prefix: PKG
---

# Package architecture

## Parts

| Part | Where | What it does |
| --- | --- | --- |
| `IPackageAccess` | `src/DevOpsMigrationPlatform.Abstractions.Storage/IPackageAccess.cs` | The one boundary runtime code uses to read and write the package |
| `IArtefactStore`, `IStateStore` | `src/DevOpsMigrationPlatform.Abstractions.Storage/` | Persistence abstractions behind the boundary for content and module state |
| `ActivePackageAccess` | `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/` | The filesystem implementation of the boundary |
| `PackagePathRouter` | `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/` | Maps a module and relative suffix to its fixed place in the layout |
| `FileSystemArtefactStore`, `FileSystemStateStore` | `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/` | Filesystem stores for content and state |
| `PackageMigrationConfigLoader` | `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/` | Loads the job config the agent wrote into `.migration/` |
| `PackageServiceCollectionExtensions` | `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/` | Registration the host composition root calls to pick the store |

## How it flows

```mermaid
flowchart TB
  Host[Agent host composition root] -- registers store --> Access[IPackageAccess]
  Module[Modules, orchestrators, extensions] -- module + suffix --> Access
  Access --> Router[PackagePathRouter]
  Router --> Root[".migration/ (config, plan, phase record, idmap.db)"]
  Router --> Org["&lt;org&gt;/.migration/"]
  Router --> Proj["&lt;org&gt;/&lt;project&gt;/ (cursors, module folders)"]
  Router --> Runs[".migration/runs/&lt;runId&gt;/ (audit, logs)"]
```

Callers name a module and a relative path, and `PackagePathRouter` turns that into a deterministic path in the layout.
State sits in four scopes: the root `.migration/`, the org `.migration/`, the project folder and the run audit folders.
Resume reads the project cursor first, then the org cursor, then the package cursor.
Cursor files carry the action they belong to, so export and import progress sit side by side.
Work item folders sort chronologically and hold one record file each, with attachments in their revision folder.
Listings stream in ordinal order and binaries stream through the boundary without being held in memory.
Each run gets an audit folder with copies of the plan and config and two append-only logs, `progress.ndjson` and `diagnostics.ndjson`.
A force-fresh run clears cursors, the phase record, the inventory marker and the plan, and keeps `idmap.db`.
The agent host composition root chooses the store; modules see the storage contracts and nothing else.

## Constraints

- R-CON-001: Source and target meet only through the package
- R-CON-002: Only migration agents write the package
- R-CON-004: Unbounded data is streamed
- R-CON-005: Every step resumes from package state
- R-PKG-001: The package is the only authority for migration state
- R-PKG-002: State lives only in the four .migration scopes
- R-PKG-003: Runtime code reaches the package only through IPackageAccess
- R-PKG-004: Callers address content by module-relative suffix only
- R-PKG-005: Run folders are audit only
- R-PKG-006: Resume reads project, then org, then package scope
- R-PKG-008: Package paths are deterministic
- R-PKG-011: Package enumeration streams in ordinal order
- R-PKG-012: Binaries stream through the boundary
- R-PKG-013: Run logs are two append-only streams
- R-PKG-019: Storage selection never reaches module code
- R-PKG-020: Every store behaves the same behind the boundary
- S-PKG-001: Package access
- S-PKG-002: Package layout

## Decisions

- ADR-0002: Filesystem Package as Source of Truth
- ADR-0003: Cursor-Based Checkpointing
- ADR-0005: Agent-Only Package Write Access
- ADR-0016: Unified Package Access
- ADR-0022: Host Composition Roots Own Storage Selection; Modules Depend Only on Storage Contracts
- ADR-0025: Storage-Neutral Error Contract for Package Meta Reset
