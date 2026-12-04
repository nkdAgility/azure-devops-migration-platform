---
kind: rules
system: agent
prefix: AGT
---

# Agent rules: work items, identities and tools

### R-AGT-029: Every work item import stage is idempotent

Create reuses a mapped target ID, fields reapply the same values, links add only missing links and remove links they added that left the snapshot, and attachments skip entries recorded in the attachment map.

- **Why:** resume repeats the interrupted stage.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/**`
- **Checked by:** `test:WorkItemOrchestratorFilterTests.ImportAsync_WithMixedMappedUnmappedAndStaleMappings_UsesDeterministicOutcomes`
- **Forbidden:** changing `revision.json` during import.
- **Source:** ADR-0003, ADR-0019
- **See:** R-PKG-015

### R-AGT-030: Comments are part of the WorkItems module

Comments are exported and imported by the WorkItems module, with deleted comments excluded by default.

- **Why:** comments share the parent revision's ordering and resume.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/**`
- **Checked by:** `test:ImportCommentsTests.ImportAsync_DoesNotCreateComment_WhenCommentIsDeleted`
- **Forbidden:** a separate comments or embedded-images `IModule`.
- **Source:** ADR-0028

### R-AGT-031: The Identities folder holds descriptors, mapping and unresolved lists

Each project's `Identities/` folder holds `descriptors.jsonl`, the operator-owned `mapping.json` and `unresolved.json`; only the operator writes `mapping.json`.

- **Why:** operators review and correct identity mapping in the package, and corrections survive every rerun.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules/IdentitiesOrchestrator.cs`
- **Checked by:** `test:IdentitiesModuleTests.ExportAsync_WritesDescriptorsJsonl_WhenIdentitiesExist`
- **Source:** ADR-0027
- **See:** S-AGT-013

### R-AGT-032: Work item and attachment IDs map in idmap.db

`.migration/Checkpoints/idmap.db` holds `work_item_map (source_id, target_id)` and `attachment_map`, and seeding never overwrites an existing mapping.

- **Why:** source IDs never equal target IDs, and resume must find earlier writes.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/Identity/**`
- **Checked by:** `test:SqliteIdMapStoreTests.SeedWorkItemMappingsAsync_DoesNotOverwriteExistingEntry`, `test:SqliteIdMapStoreTests.SeedWorkItemMappingsAsync_WhenDuplicateCandidatesExist_UsesDeterministicFirstMapping`
- **Source:** ADR-0003
- **See:** R-PKG-014

### R-AGT-033: The ID map is seeded from the target when a resolution strategy is set

When the WorkItems resolution strategy is TargetField or TargetHyperlink, import seeds the ID map from the target at startup and writes a provenance marker on every item it creates.

- **Why:** reruns into a populated target must find work items already created.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/WorkItemResolution/**`
- **Checked by:** `test:WorkItemResolutionStrategiesTests.ImportAsync_CreatesNewWorkItem_WithProvenanceInTheSameSave`
- **Source:** ADR-0028
- **See:** R-AGT-014

### R-AGT-034: Configured regex runs with a match timeout

Regex patterns from configuration are validated at startup and run with a match timeout.

- **Why:** a careless pattern must not hang a migration.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Tools/**`
- **Checked by:** `test:NodeTranslationOptionsValidatorTests.Validate_AreaPathMapping_LookbehindPatternRejectedByRuntimeOptions_Fails`
- **Source:** ADR-0026
- **See:** S-AGT-012/G4

### R-AGT-035: Unresolved identities warn and fall back

An identity Prepare leaves unresolved is reported as a warning finding and does not block import; translation falls back to the configured default identity, then to the source value.

- **Why:** unmatched people should not stop a migration by default.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Tools/IdentityTranslation/**`, `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/**`
- **Checked by:** `test:IdentityMappingValidatorTests.EvaluateAsync_ReturnsWarningFindings_WhenIdentityMappingServiceLeavesEntriesUnresolved`, `test:IdentityTranslationToolPurityTests.Translate_Unresolved_FallsBackToConfiguredDefault`
- **Source:** ADR-0026
- **See:** S-AGT-013/G2

### R-AGT-036: A field transform failure halts the import

An exception from a field transform is logged and rethrown, so the task fails.

- **Why:** a half-transformed work item on the target cannot be undone.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Tools/FieldTransform/**`
- **Checked by:** review
- **Source:** ADR-0026
- **See:** R-AGT-025

### R-AGT-037: Removing or renaming a transform type bumps ConfigVersion

Removing or renaming a field transform type requires a ConfigVersion increment; adding one does not.

- **Why:** old configs must fail clearly instead of binding wrongly.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Tools/FieldTransform/**`
- **Checked by:** review
- **Source:** ADR-0026
