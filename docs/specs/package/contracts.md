---
kind: contracts
system: package
prefix: PKG
---

# Package contracts

### S-PKG-001: Package access

The one caller-facing way for runtime code to read and write the package; it routes typed intents to the stores beneath it.

- **Owner:** system:package, `src/DevOpsMigrationPlatform.Abstractions.Storage/IPackageAccess.cs`
- **Consumers:** system:agent (modules, orchestrators, workers, checkpointing, phase tracking, package-backed logging)
- **Kind:** in-process interface
- **Surface:** `IPackageAccess`, `IPackageContentAddress`, `RelativePathAddress`, `PackageContentContext`, `PackageMetaContext`, `PackageLogContext`, `PackageIndexContext`, `PackageContentKind`, `PackageMetaKind`, `PackageLogStream`, `PackagePayload`, `PackageMetaPayload`, `PackageLogPayload`, `PackageMetaResult`
- **Guarantees:**
  1. The boundary owns organisation, project, module-root, metadata and run-log routing; callers supply only a module-owned relative suffix.
  2. A metadata write with `RelatedToRun` writes the authoritative copy first, then the run audit copy.
  3. `ResetMetaAsync` is the only removal verb, and it removes metadata only.
  4. Callers never see `System.IO` exception types; missing metadata is a no-op or `PackageMetaNotFoundException`.
  5. Module content requires Organisation, Project and Module; non-module files at package, org or project level use the Index verbs with a bare file name.
  6. Run logs are append-only.
- **Forbidden:** a second caller-facing package abstraction; changing this surface without an ADR; package-root paths built in runtime flow code.
- **Checked by:** `test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis`, `test:PackageMetaRoutingTests.PersistMetaAsync_RelatedToRunTrue_WritesAuthoritativeAndRunAuditCopies`, `test:PackageMetaResetErrorContractTests.ResetMetaAsync_MissingMeta_DoesNotThrowFileSystemException`, `test:PackagePathRouterTests.ResolveIndexPath_PathInFileName_ThrowsValidationException`
- **Source:** ADR-0016, ADR-0022, ADR-0025

### S-PKG-002: Package layout

The on-disk folder format that export writes and import reads.

- **Owner:** system:package, `src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/PackagePathRouter.cs`
- **Consumers:** system:agent, system:cli (read-only)
- **Kind:** file-format
- **Surface:** root `.migration/` (`migration-config.json`, `plan.json`, `inventory.complete.json`, `prepare-report.json`, `prepare-probe.json`, `job.json`, `errors.json`, `Readiness/`, `Checkpoints/job.phase.json`, `idmap.db`, `export_progress.db`, `agent.lock`); `.migration/runs/<yyyyMMdd-HHmmss>/` (`job.json`, `config.json`, `audit/`, `logs/`); `<org>/.migration/`; `<org>/<project>/` (`.migration/`, one folder per module such as `WorkItems/` and `Identities/mapping.json`)
- **Guarantees:**
  1. Every path above is produced only by `PackagePathRouter`.
- **Forbidden:** state files outside the locations named in R-PKG-002.
- **Checked by:** `test:PackagePathRouterTests.ResolveMetaPath_MigrationConfig_UsesAuthoritativePath`, `test:PackagePathRouterTests.ResolveLogPath_Progress_UsesRunLogsFolder`
- **Source:** ADR-0002, ADR-0008, ADR-0016
