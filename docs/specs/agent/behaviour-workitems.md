---
kind: behaviour
system: agent
prefix: AGT
---

# Work item behaviour

### B-AGT-027: Export writes each revision in its canonical folder

Export writes each revision's full content to `WorkItems/yyyy-MM-dd/<ticks>-<workItemId>-<revisionIndex>/revision.json`.

- **Proven by:** `test:WorkItemExportOrchestratorTests.BuildFolderPath_ProducesCanonicalFormat`, `test:WorkItemExportOrchestratorTests.ExportAsync_SerialisesFull_WorkItemRevision_NotJustMetadata`
- **Seams:** S-PKG-002
- **Rules:** R-PKG-009

### B-AGT-028: The export cursor follows attachments

Export writes one cursor per revision, only after that revision's attachments are written.

- **Proven by:** `test:WorkItemExportOrchestratorTests.ExportAsync_CursorWrittenAfterAttachments`, `test:WorkItemExportOrchestratorTests.ExportAsync_WritesOneCursorPerRevision`
- **Seams:** S-AGT-005

### B-AGT-029: Export downloads only new attachments

Export downloads an attachment only when its URL differs from the previous revision's, and counts a failed fetch without stopping.

- **Proven by:** `test:WorkItemExportOrchestratorTests.ExportAsync_DeltaDetection_SkipsSameUrlOnAdjacentRevisions`, `test:WorkItemExportOrchestratorTests.ExportAsync_DeltaDetection_DownloadsDifferentUrls`, `test:WorkItemExportOrchestratorTests.ExportAsync_AttachmentFailure_IncrementsFailedCounter`
- **Rules:** R-PKG-010

### B-AGT-030: Export resumes from its cursor

A resumed export skips revisions already written, including when the source delivers items out of order.

- **Proven by:** `test:WorkItemExportOrchestratorTests.ExportAsync_WhenCursorSet_SkipsAlreadyExportedRevisions`, `test:WorkItemExportOrchestratorTests.ExportAsync_WhenCursorSet_OutOfOrderDelivery_DoesNotSkipUnexportedOlderItems`, `test:WorkItemExportOrchestratorTests.FastForward_WritesOnlyNewRevisionsWhenPartiallyExported`
- **Seams:** S-AGT-005
- **Rules:** R-CON-005

### B-AGT-031: Export emits progress per work item

Export emits a progress event for each work item it completes.

- **Proven by:** `test:WorkItemExportOrchestratorTests.ExportAsync_EmitsProgressPerWorkItem`
- **Rules:** R-AGT-041

### B-AGT-032: Embedded images are captured on export

Export downloads images that HTML and Markdown fields reference, once per URL per document, and rewrites each reference to the local file; an unreachable image keeps its URL.

- **Proven by:** `test:EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_WhenAdoImageUrl_DownloadsAndRewritesSrc`, `test:EmbeddedImageExportServiceTests.ExportImagesFromMarkdownAsync_WhenMarkdownImageUrl_RewritesToLocalFilename`, `test:EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_WhenSameUrlTwice_DownloadsOnce`, `test:EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_When404_PreservesUrlAndContinues`
- **Rules:** R-PKG-010

### B-AGT-033: Field filters combine with AND

An include filter rejects an item missing the field, an exclude filter passes it, and all filters must pass.

- **Proven by:** `test:WorkItemFieldFilterEvaluatorTests.PassesFilters_AndSemantics_OneFailsReturnsFalse`, `test:WorkItemFieldFilterEvaluatorTests.PassesFilters_Regex_MissingField_ReturnsFalse`, `test:WorkItemFieldFilterEvaluatorTests.PassesFilters_NotRegex_MissingField_ReturnsTrue`

### B-AGT-034: Filters apply to inventory, export and import

Inventory counts and export writes only work items that pass the filters; import decides once per work item on its last revision, and an empty result completes successfully.

- **Proven by:** `test:InventoryServiceScopeTests.InventoryService_FilterScope_CountsOnlyMatchingWorkItems`, `test:WorkItemExportOrchestratorTests.ExportAsync_WithFilterAndMatchingItems_OnlyExportsMatchingWorkItems`, `test:FilterScopeImportTests.ImportAsync_EvaluatesLastRevisionOnly_WhenFilteringWorkItems`, `test:FilterScopeImportTests.ImportAsync_CompletesSuccessfully_WhenZeroWorkItemsPassFilter`

### B-AGT-035: Import replays revisions in order from one enumeration

Import enumerates revision folders once, in lexicographic order, runs each through the stages in order and calls only the target.

- **Proven by:** `test:StreamingImportReplayTests.ImportAsync_ProcessesEachRevision_InLexicographicFolderOrder`, `test:StreamingImportReplayTests.ImportAsync_EnumeratesOnceSteaming_WhenManyRevisionFolders`, `test:StreamingImportReplayTests.ImportAsync_CallsOnlyTargetApi_NeverSourceApi`, `test:WorkItemRevisionStagePipelineTests.StageNames_ContainsFiveStagesInExecutionOrder`
- **Rules:** R-CON-001, R-CON-004, R-PKG-011

### B-AGT-036: Import skips completed folders and resumes at the next stage

A resumed import skips folders at or before the cursor and resumes a partly processed folder at the stage after the last recorded one.

- **Proven by:** `test:ImportResumeDecisionResolverTests.Resolve_FolderBeforeLastProcessed_Skips`, `test:ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageAppliedFields_ResumesAtAppliedLinks`, `test:RerunDeltaImportTests.ImportAsync_SkipsCompletedFolders_WhenResumingFromCursor`, `test:WorkItemResolutionProcessorTests.ProcessAsync_WhenResumingFromAppliedLinks_SkipsCreatedOrUpdatedAndAppliedFields`
- **Seams:** S-AGT-005
- **Rules:** R-PKG-015

### B-AGT-037: Import never duplicates target work items

A revision whose source item has a valid mapping updates that target item; otherwise import creates one and records the mapping.

- **Proven by:** `test:PreventDuplicateWorkItemsTests.ProcessAsync_CreatesNewWorkItemAndRecordsMapping_WhenNoMappingExists`, `test:PreventDuplicateWorkItemsTests.ProcessAsync_SkipsCreation_WhenValidMappingExists`, `test:WorkItemResolutionProcessorTests.ProcessAsync_WhenWorkItemAlreadyMapped_DoesNotCreateDuplicate`
- **Rules:** R-AGT-029, R-AGT-032

### B-AGT-038: Attachments upload once

Import uploads an attachment only when it has no recorded mapping, records the mapping after upload, and skips an attachment missing from the package.

- **Proven by:** `test:AttachmentReplayServiceTests.ReplayAsync_UploadsUnmappedAttachment_AndPersistsMapping`, `test:AttachmentReplayServiceTests.ReplayAsync_WhenAttachmentBinaryNotInEnumeratedSet_SkipsUpload`, `test:SqliteIdMapStoreTests.SetAttachmentMappingAsync_ThenGet_ReturnsAttachmentId`
- **Rules:** R-AGT-029

### B-AGT-079: Import removes links the source dropped

Import records the keys of the links it applied to each item. At each revision it removes, in the same save and before any adds, the recorded links the revision no longer has, then records the revision's keys before the cursor moves. A link import did not add, and the provenance link, are never removed. A parent's link to a child that import has given another parent is left out: the child's own revision makes the move.

- **Proven by:** `test:RevisionFolderProcessorTests.ProcessAsync_ExistingItem_RemovesLinksThatLeftTheSnapshot`, `test:RevisionFolderProcessorTests.ProcessAsync_ChildLink_WaitsWhileTheChildStillHasAnotherParent`, `test:RevisionFolderProcessorTests.ProcessAsync_NewItem_RecordsItsLinksButNotTheProvenanceMarker`
- **Rules:** R-AGT-029
- **Source:** ADR-0037

### B-AGT-039: Force-fresh import keeps the ID map

A force-fresh import deletes the cursor and keeps the ID map.

- **Proven by:** `test:RerunDeltaImportTests.ImportAsync_DeletesCursorButPreservesIdMap_WhenForceFreshMode`
- **Rules:** R-PKG-014

### B-AGT-040: Comments and embedded images are replayed

Import creates target comments from comment folders and inline comments, skips deleted comments, and uploads embedded images and rewrites their references.

- **Proven by:** `test:ImportCommentsTests.ImportAsync_CreatesComment_WhenCommentFolderPresentAndExtensionEnabled`, `test:ImportCommentsTests.ImportAsync_CreatesInlineComment_WhenRevisionFolderContainsNonDeletedComment`, `test:ImportCommentsTests.ImportAsync_DoesNotCreateComment_WhenCommentIsDeleted`, `test:ImportEmbeddedImagesTests.ProcessAsync_UploadsImageAndRewritesUrl_WhenEmbeddedImagesExtensionEnabled`
- **Rules:** R-AGT-030

### B-AGT-041: Replay levers switch work off cleanly

A disabled comments, attachments or embedded-images switch skips that work and keeps original content, and field transforms cannot be on while revision replay is off.

- **Proven by:** `test:ImportCommentsTests.ImportAsync_SkipsCommentFolders_WhenCommentsExtensionDisabled`, `test:ImportEmbeddedImagesTests.ProcessAsync_SkipsUploadAndPreservesOriginalUrl_WhenEmbeddedImagesExtensionDisabled`, `test:WorkItemsModuleImportTests.ImportAsync_WhenReplayLeversDisableAttachmentsAndImages_PassesDisabledExtensionsToProcessor`, `test:WorkItemOptionsValidatorTests.Validate_RevisionReplayDisabledAndFieldTransformEnabled_Fails`
- **Rules:** R-AGT-012

### B-AGT-042: Target-side resolution seeds mappings and records provenance

With a TargetField or TargetHyperlink strategy, import seeds mappings from the target and skips creating items already there, and every new item gets a provenance marker.

- **Proven by:** `test:WorkItemResolutionStrategiesTests.ImportAsync_CallsSeedAsync_AndSkipsCreation_WhenTargetFieldStrategySeededMapping`, `test:WorkItemResolutionStrategiesTests.ImportAsync_CallsSeedAsync_AndSkipsCreation_WhenTargetHyperlinkStrategySeededMapping`, `test:WorkItemResolutionStrategiesTests.ImportAsync_CreatesNewWorkItem_WithProvenanceInTheSameSave`
- **Rules:** R-AGT-033

### B-AGT-043: An empty ID map is rebuilt from provenance without overwriting

When the ID map is empty, import seeds it from target provenance markers and never overwrites an existing mapping.

- **Proven by:** `test:RebuildIdMapFromTargetTests.ImportAsync_SeedsIdMapFromProvenanceMarkers_WhenIdmapIsEmpty`, `test:RebuildIdMapFromTargetTests.ImportAsync_PreservesExistingMapping_WhenSeedAttemptsToOverwrite`
- **Rules:** R-AGT-032

### B-AGT-044: The revision watermark only moves up

Import skips revisions at or below a work item's recorded watermark, and the watermark ignores lower values.

- **Proven by:** `test:RevisionLevelProgressTrackingTests.ImportAsync_SkipsRevisionsAtOrBelowWatermark_WhenWatermarkSet`, `test:RevisionLevelProgressTrackingTests.UpdateLastRevisionIndexAsync_IgnoresLowerValue_WhenWatermarkAlreadyHigher`, `test:RerunDeltaImportTests.ImportAsync_SkipsAlreadyAppliedRevisions_ViaWatermark`

### B-AGT-045: Stale mappings are found and skipped

The integrity check returns mappings whose target items no longer exist, and import records a skip for a deleted mapped target and advances the cursor.

- **Proven by:** `test:IdMapIntegrityCheckTests.CheckIntegrityAsync_ReturnsStaleEntries_WhenSomeMappedTargetsDoNotExist`, `test:PreventDuplicateWorkItemsTests.ProcessAsync_RecordsSkipAndAdvancesCursor_WhenMappedTargetWorkItemDeleted`

### B-AGT-046: Identity fields resolve once per revision before write

Identity field values resolve through identity mapping before the revision is written, once per distinct value.

- **Proven by:** `test:WorkItemResolutionProcessorTests.ProcessAsync_WhenIdentityFieldPresent_ResolvesViaIdentityMappingService`, `test:WorkItemResolutionProcessorTests.ProcessAsync_WhenIdentityValueAppearsInMultipleFields_ResolvesOnlyOncePerRevision`
- **Seams:** S-AGT-014

### B-AGT-047: Node readiness runs, translated, before revision replay

WorkItems import makes required nodes ready, using translated paths, before replaying the first revision; with the skip option on, a revision on an external area path is skipped and no node is created.

- **Proven by:** `test:WorkItemsModuleImportTests.ImportAsync_DispatchesNodeReadinessBeforeRevisionReplay`, `test:NodeReadinessOrchestratorTests.ExecuteAsync_ReferencedPaths_TranslatesBeforeCreatingNodes`, `test:WorkItemResolutionProcessorTests.ProcessAsync_WhenAreaPathIsExternalAndSkipEnabled_SkipsRevisionBeforeFieldReplay`, `test:NodeReadinessOrchestratorTests.ExecuteAsync_ReferencedPaths_WithExternalAreaAndSkipEnabled_SkipsNodeCreation`
- **Rules:** R-AGT-013
