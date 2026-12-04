---
kind: behaviour
system: agent
prefix: AGT
---

# Module and tool behaviour

### B-AGT-051: The field transform tool is a stateless singleton

The field transform tool is registered once and holds no state between revisions.

- **Proven by:** `test:FieldTransformToolLifetimeTests.FieldTransformTool_IsRegisteredAsSingleton`, `test:FieldTransformToolTests.ApplyTransforms_IsStatelessAcrossInvocations`
- **Seams:** S-AGT-009/G1
- **Rules:** R-AGT-018

### B-AGT-052: Field transform types apply their documented effect

Each transform type changes only its target field as configured; CopyField writes `defaultValue` only when the source field is absent, and MapValue keeps the value and warns on a miss.

- **Proven by:** `test:CopyFieldTransformTests.Apply_WhenSourceFieldExists_CopiesValueToTarget`, `test:CopyFieldTransformTests.Apply_WhenSourceFieldAbsent_UsesDefaultValue`, `test:CopyFieldTransformTests.Apply_WhenSourceFieldIsEmptyString_CopiesEmptyString_NotDefault`, `test:MapValueTransformTests.Apply_WhenValueNotFoundInMap_PreservesOriginalAndLogsWarning`, `test:ExcludeFieldTransformTests.Apply_WhenFieldExists_RemovesFieldFromDictionary`, `test:CalculateFieldTransformTests.Apply_WithArithmeticExpression_ComputesResult`, `test:TreeToTagTransformTests.Apply_SplitsPathSegmentsIntoTags`
- **Seams:** S-AGT-012

### B-AGT-053: Transform groups run in order and can be switched off

Groups and transforms run in configured order, each fed the previous output; a group with `applyTo` runs only for listed types, and a disabled tool, group or rule is skipped.

- **Proven by:** `test:FieldTransformPipelineTests.Execute_GroupsExecuteInOrder_OutputFeedsNextTransform`, `test:FieldTransformPipelineTests.Execute_WithApplyToFilter_SkipsNonMatchingType`, `test:FieldTransformPipelineTests.Execute_WithDisabledGroup_SkipsGroup`, `test:FieldTransformPipelineTests.Execute_WithDisabledTransform_SkipsTransform`, `test:FieldTransformToolTests.IsEnabledForPhase_WhenDisabled_ReturnsFalse`
- **Seams:** S-AGT-012/G1

### B-AGT-054: Invalid transform configuration fails with every error listed

Unknown or missing types, invalid regex and identity-field targets fail options validation, all rule errors are reported together, and more than 100 transforms logs a warning.

- **Proven by:** `test:FieldTransformOptionsValidatorTests.Validate_UnknownTransformType_Fails`, `test:FieldTransformOptionsValidatorTests.Validate_MultipleRuleErrors_ReportsAll`, `test:FieldTransformOptionsValidatorTests.Validate_IdentityFieldAsTargetField_Fails`, `test:FieldTransformFactoryTests.Create_WithIdentityFieldAsTargetField_ThrowsInvalidOperationException`, `test:RegexFieldTransformTests.Constructor_WithInvalidPattern_ThrowsArgumentException`, `test:FieldTransformToolTests.Constructor_WhenMoreThan100Transforms_LogsWarning`
- **Seams:** S-AGT-012/G3, S-AGT-012/G4

### B-AGT-055: Transforms run only in their declared phase

A transform runs only in its declared phase: export, import or both.

- **Proven by:** `test:ExportPhaseTransformDslTests.IsEnabledForPhase_WithEnabledExportConfiguration_ReturnsTrueForExport`, `test:ExportPhaseTransformDslTests.IsEnabledForPhase_WithDisabledConfiguration_ReturnsFalseForExport`
- **Seams:** S-AGT-012

### B-AGT-056: Tag transforms de-duplicate case-insensitively

Tag-producing transforms append with the `"; "` separator and drop case-insensitive duplicates.

- **Proven by:** `test:FieldTransformPipelineTests.Execute_WithTagTransform_DeduplicatesTags`, `test:MergeToTagTransformTests.Apply_DeduplicatesTagsCaseInsensitively`, `test:FieldToTagTransformTests.Apply_WhenTagsAlreadyExist_AppendsSeparated`
- **Seams:** S-AGT-012/G5

### B-AGT-057: Node translation applies the first matching rule

Paths are trimmed and matched case-insensitively against ordered regex rules, and the first match's replacement, with capture groups, is used; a disabled tool translates nothing.

- **Proven by:** `test:NodeTranslationToolTests.TranslatePath_FirstMatchingRuleWins`, `test:NodeTranslationToolTests.TranslatePath_MatchingIsCaseInsensitive`, `test:NodeTranslationToolTests.TranslatePath_WhitespaceTrimmedBeforeProcessing`, `test:NodeTranslationToolTests.TranslatePath_WhenRuleMatchesWithCaptureGroups_AppliesReplacement`, `test:NodeTranslationToolTests.IsEnabled_ReturnsFalse_WhenToolConfiguredAsDisabled`
- **Rules:** R-AGT-034

### B-AGT-058: Unmatched paths swap the project; foreign paths are external

A path with no matching rule that starts with the source project gets the target project, a path from another project is marked external, and a language override first normalises the localised root.

- **Proven by:** `test:NodeTranslationToolTests.TranslatePath_WhenNoRuleMatches_AutoSwapsProjectName`, `test:NodeTranslationToolTests.TranslatePath_WhenPathFromOtherProject_MarksAsExternal`, `test:NodeTranslationToolTests.TranslatePath_AreaLanguageOverride_NormalisesLocalisedRootThenAutoSwaps`, `test:NodeTranslationToolTests.TranslatePath_IterationLanguageOverride_NormalisesLocalisedRootThenAutoSwaps`

### B-AGT-059: Node validation lists every external path

Validation reports each referenced path that no rule or project swap can anchor.

- **Proven by:** `test:NodeTranslationValidatorTests.ValidateAsync_ExternalPath_ReportsUnanchored`, `test:NodeTranslationValidatorTests.ValidateAsync_MultipleExternalPaths_AllReported`

### B-AGT-060: Node creators build missing ancestors root to leaf

Ensuring a path creates every missing ancestor in order and never an empty leaf from a trailing separator, on every connector.

- **Proven by:** `test:AzureDevOpsNodeCreatorTests.EnsureExistsAsync_AreaPath_CreatesMissingHierarchyWithClassificationNodesApi`, `test:AzureDevOpsNodeCreatorTests.EnsureExistsAsync_PathWithTrailingSeparator_DoesNotCreateEmptyLeafNode`, `test:TfsNodeCreatorTests.EnsureExistsAsync_AreaPath_CreatesMissingHierarchy`, `test:SimulatedNodeCreatorTests.EnsureExistsAsync_AreaPath_AddsHierarchyToInMemoryStructure`
- **Rules:** R-CON-010

### B-AGT-061: Node export and import resume without duplicates

Node export writes the full area and iteration tree; import replicates it or ensures referenced paths, sets iteration dates, records each created node and skips recorded nodes next run.

- **Proven by:** `test:ClassificationTreeCaptureTests.CaptureAsync_WritesArtifactWithAreaAndIterationNodes`, `test:NodesModuleTests.ImportAsync_CallsReplicateSourceTree_WhenOptionEnabled`, `test:NodeEnsurerTests.ReplicateSourceTreeAsync_ResumesAndSkipsAlreadyReplicatedNodes`, `test:NodeEnsurerTests.ReplicateSourceTreeAsync_SetsIterationDatesWhenProvided`, `test:NodeReadinessOrchestratorTests.ExecuteAsync_CreatedNodePaths_ArePersistedAndSkippedOnNextRun`
- **Rules:** R-CON-005

### B-AGT-062: Identity export writes one descriptor per line

Identities export writes each source identity as one JSON line in `descriptors.jsonl`.

- **Proven by:** `test:IdentitiesModuleTests.ExportAsync_WritesDescriptorsJsonl_WhenIdentitiesExist`
- **Rules:** R-AGT-031

### B-AGT-063: Prepare matches identities by UPN, then unique display name

Identity Prepare matches by case-insensitive UPN, then by normalised display name, and leaves ambiguous matches unresolved.

- **Proven by:** `test:IdentitiesOrchestratorPrepareTests.PrepareAsync_UpnMatch_CachesResolvedTarget`, `test:IdentitiesOrchestratorPrepareTests.PrepareAsync_DisplayNameMatch_WhenNoUpn_CachesResolvedTarget`, `test:IdentitiesOrchestratorPrepareTests.PrepareAsync_AmbiguousDisplayName_LeavesUnresolved`, `test:DisplayNameIdentityMatchingStrategyTests.Match_WhitespaceAndUnicodeNfc_AreNormalised`
- **Seams:** S-AGT-013/G2, S-AGT-013/G3

### B-AGT-064: Identity translation falls back in a fixed order

Translation returns the operator override, else the prepared match, else the configured default, else the source value, with case-insensitive lookups.

- **Proven by:** `test:IdentityTranslationToolPurityTests.Translate_ExplicitOverride_WinsOverPreparedAndDefault`, `test:IdentityTranslationToolPurityTests.Translate_PreparedMatch_UsedWhenNoOverride`, `test:IdentityTranslationToolPurityTests.Translate_Unresolved_FallsBackToConfiguredDefault`, `test:IdentityTranslationToolPurityTests.Translate_Unresolved_NoDefault_PassesSourceThrough`, `test:IdentityTranslationToolPurityTests.Translate_LookupsAreCaseInsensitive`
- **Seams:** S-AGT-013/G2
- **Rules:** R-AGT-035

### B-AGT-065: Module validation rejects missing or malformed artefacts

Identities, Nodes and Teams validation add an error when their artefact is missing, malformed or lacks required fields.

- **Proven by:** `test:IdentitiesModuleTests.ValidateAsync_AddsError_WhenDescriptorsFileMissing`, `test:IdentitiesModuleTests.ValidateAsync_AddsError_WhenDescriptorFieldMissing`, `test:NodesModuleTests.ValidateAsync_AddsError_WhenSourceTreeJsonMissing`, `test:TeamsModuleTests.ValidateAsync_AddsError_WhenTeamJsonIsMalformed`
- **Seams:** S-AGT-006/G4

### B-AGT-066: Prepare writes a readiness report per module

Prepare writes a report of resolved items and findings for WorkItems, Nodes and Teams.

- **Proven by:** `test:WorkItemsModulePrepareTests.PrepareAsync_WritesResolvedReport_WhenRevisionArtefactsArePresent`, `test:NodesPrepareValidationTests.PrepareAsync_ValidSourceTree_ReportsResolvedNodesAndNoFindings`, `test:TeamsPrepareValidationTests.PrepareAsync_ValidTeamArtefacts_ReportsResolvedTeamsAndNoFindings`
- **Rules:** R-AGT-020

### B-AGT-067: Blocking Prepare findings give ChangesRequired

Missing target node paths, missing attachment or image binaries and transform fields absent from the package are reported as findings, and a blocking finding makes readiness `ChangesRequired`.

- **Proven by:** `test:ImportPreparerTests.PrepareAsync_ReturnsChangesRequired_WhenBlockingFindingsExist`, `test:NodePathValidatorTests.EvaluateAsync_ReturnsBlockingFindings_WhenDistinctPathsAreMissingOnTarget`, `test:WorkItemsModulePrepareTests.PrepareAsync_WritesBlockingFindings_WhenAttachmentAndImageBinariesAreMissing`, `test:WorkItemsModulePrepareTests.PrepareAsync_WritesFieldTransformFinding_WhenConfiguredFieldIsMissingFromExportedRevisions`
- **Seams:** S-AGT-011/G2

### B-AGT-068: Unresolved identities warn in Prepare without blocking

Prepare reports unresolved identities as warnings and completes, on every connector.

- **Proven by:** `test:IdentityMappingValidatorTests.EvaluateAsync_ReturnsWarningFindings_WhenIdentityMappingServiceLeavesEntriesUnresolved`, `test:PrepareFeaturesDslTests.Prepare_UnresolvedIdentities_CompletesWithWarningTelemetry_ForSimulated`, `test:PrepareFeaturesDslTests.Prepare_UnresolvedIdentities_CompletesWithWarningTelemetry_ForAzureDevOpsServices`
- **Seams:** S-AGT-011/G3
- **Rules:** R-AGT-035

### B-AGT-069: Work item type checks use the mapped target type

Prepare checks work item types against the target after applying configured type mapping.

- **Proven by:** `test:WorkItemTypeValidatorTests.EvaluateAsync_UsesMappedTargetType_WhenFieldTransformMapValueConfigured`
- **Seams:** S-AGT-011

### B-AGT-070: Team extensions are independently switchable

Each Teams extension is enabled by default and can be disabled on its own, and the default scope is all teams.

- **Proven by:** `test:ModuleOptionsConfigurationTests.TeamsModuleOptions_CanDisableIndividualExtensions`, `test:ModuleOptionsConfigurationTests.TeamsModuleOptions_ExtensionDefaults_AreAllEnabled`, `test:ModuleOptionsConfigurationTests.TeamsModuleOptions_DefaultScope_IsAll`
- **Rules:** R-AGT-012

### B-AGT-071: Teams export writes one byte-stable file per team in scope

Teams export writes one team file per team in scope, filtered by a case-insensitive name list, and settings byte for byte as returned.

- **Proven by:** `test:TeamsModuleTests.ExportAsync_WritesTeamJson_PerTeam`, `test:TeamsModuleTests.ExportAsync_AppliesFilter_WhenScopeIsTeams`, `test:TeamExtensionParityTests.TeamsCorePipeline_WhenSettingsReturned_WritesSettingsJsonByteForByte`
- **Rules:** R-PKG-008

### B-AGT-072: Team paths are translated or skipped with a warning

Team area and iteration paths go through node translation, pass through when no tool is configured, and are skipped with a warning when untranslatable.

- **Proven by:** `test:TeamsModuleTests.ImportAsync_TranslatesIterationPaths_ViaNodeTranslationTool`, `test:TeamsModuleTests.ImportAsync_AssignsIterations_WithPathPassThrough_WhenNoTranslationTool`, `test:TeamsModuleTests.ImportAsync_SkipsIteration_WhenPathUntranslatable_GAP005`, `test:TeamsModuleTests.ImportTeamAreaPaths_DoesNotCallSetAreaPaths_WhenDefaultPathUntranslatable`

### B-AGT-073: Team members are added through identity mapping

Members are added under their mapped target identity, and a member that resolves only to the default identity is skipped.

- **Proven by:** `test:TeamsModuleTests.ImportAsync_AddsMembersWithIdentityMapping`, `test:TeamsModuleTests.ImportTeam_SkipsMember_WhenIdentityResolvesToDefault_GAP006`, `test:TeamsModuleTests.ImportTeam_AddsMember_WhenIdentityResolvesToNonDefault_GAP006`
- **Seams:** S-AGT-013

### B-AGT-074: Team capacity is exported and set per iteration

Capacity is written to its own artefact on export and set for each iteration on import, and skipped when its extension is off.

- **Proven by:** `test:TeamExportCapacityTests.CapacityExtension_WhenCapacityEnabled_WritesCapacityToSeparateArtifact`, `test:TeamsModuleTests.ImportAsync_SetsCapacity_ForEachIteration`, `test:TeamsModuleTests.ImportAsync_SkipsCapacity_WhenCapacityExtensionDisabled`
- **Rules:** R-AGT-011

### B-AGT-075: Board configuration is skipped when the connector lacks it

When the connector does not declare the board capability, the board extension emits BoardConfigSkipped and writes nothing.

- **Proven by:** `test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport`
- **Seams:** S-CNX-002
- **Rules:** R-AGT-015

### B-AGT-076: Board export captures five board aspects

Board export writes columns with WIP limits and state mappings, swimlanes, card rules, backlog metadata and taskboard columns, without backlog visibility flags.

- **Proven by:** `test:BoardConfigTeamExtensionTests.Export_WhenBoardColumnsEnabled_WritesBoardConfigJson`, `test:BoardConfigTeamExtensionTests.Export_WhenSwimLanesExist_WritesBoardConfigWithSwimLanes`, `test:BoardConfigTeamExtensionTests.Export_WhenCardRulesExist_WritesCardRulesToBoardConfig`, `test:BoardConfigTeamExtensionTests.Export_WhenTaskboardColumnsExist_WritesTaskboardColumns`, `test:BoardConfigTeamExtensionTests.Export_DoesNotWriteBacklogVisibilityFlags`

### B-AGT-077: Board import applies each aspect per board and tolerates gaps

Import updates each aspect on each matching target board; a missing board or team is skipped with a warning, and a state mapping to an absent target state is dropped and reported.

- **Proven by:** `test:BoardConfigTeamExtensionTests.Import_WhenReplaceMode_UpdatesBoardColumnsPerBoard`, `test:BoardConfigTeamExtensionTests.Import_WhenReplaceMode_UpdatesTaskboardColumns`, `test:BoardConfigTeamExtensionTests.Import_WhenBoardAbsentFromTarget_LogsWarningAndContinuesOtherBoards`, `test:BoardConfigTeamExtensionTests.Import_WhenStateMappingReferencesAbsentTargetState_OmitsMappingAndContinues`, `test:BoardConfigMergeToolTests.FilterInvalidStateMappings_OmitsUnknownStates_AndReportsThem`

### B-AGT-078: Board aspects switch off and import mode governs overwrite

Each board aspect is skipped when its switch is off; replace applies the package idempotently, merge keeps target-only items, and skip leaves configured targets alone.

- **Proven by:** `test:BoardConfigTeamExtensionTests.Export_WhenCardRulesDisabled_OmitsCardRules`, `test:BoardConfigTeamExtensionTests.Import_WhenColumnsDisabled_SkipsColumnUpdates`, `test:BoardConfigTeamExtensionTests.Import_WhenMergeMode_PreservesTargetOnlyColumns`, `test:BoardConfigTeamExtensionTests.Import_WhenSkipModeAndTargetHasConfig_SkipsAllUpdates`, `test:BoardConfigTeamExtensionTests.Import_WhenReplaceModeRunTwice_ProducesIdenticalTargetState`
