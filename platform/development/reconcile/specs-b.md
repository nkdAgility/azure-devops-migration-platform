# Reconcile: old feature specs, second half (specs/ folders 23-44 by name)

Scope: the 22 folders under `specs/` sorted by name, positions 23 to 44:

| # | Folder | FR/SC count read | Has FR list |
|---|---|---|---|
| 23 | 021.1-simulated-infrastructure | design analysis, no FRs | no |
| 24 | 021.2-separation-of-concerns | design spec, no FRs | no |
| 25 | 022-workitem-field-mapping | 24 FR / 5 SC | yes |
| 26 | 023-workitems-nodestructure-tool | 33 FR / 10 SC | yes |
| 27 | 023.5-tfsmigrationagent-architectural-consistency | design analysis, no FRs | no |
| 28 | 024-teams-module | 43 FR / 19 SC | yes |
| 29 | 025-agent-config-package | 14 FR / 5 SC | yes |
| 30 | 025.1-fold-to-job | FR table (11) + 6 scenarios | table |
| 31 | 028-ioptions-schema-gen | 19 FR / 12 SC | yes |
| 32 | 028.1-task-bootstrap | 12 FR / 7 SC | yes |
| 33 | 028.2-job-execution-by-task | 14 FR | yes |
| 34 | 029-import-workitems-attachments-nodes | 52 FR / 9 SC | yes |
| 35 | 030-module-analiser-refactor | 27 FR / 8 SC | yes |
| 36 | 031-platform-metrics-unification | design decisions D1-D12, no FRs | no |
| 37 | 032-icapture-interface | 16 FR / 5 SC | yes |
| 38 | 033-runtime-state-categories | 14 FR / 5 SC | yes |
| 39 | 034-package-manager-adoption | 18 FR / 5 SC | yes |
| 40 | 035-workitem-import-support | 32 FR / 7 SC | yes |
| 41 | 036-test-project-lifecycle | 10 FR / 4 SC | yes |
| 42 | 037-workitem-resolution-arch | 14 FR / 10 SC | yes |
| 43 | 038-close-dsl-gaps | 20 FR / 6 SC | yes |
| 44 | 039-team-board-settings | 18 FR / 6 SC | yes |

Method: FR/SC lines extracted from each `spec.md`; test names verified against an index of every `[TestMethod]`/`[DataTestMethod]` under `tests/` (1,722 unique Class.Method, built from source on HEAD of this worktree). A B- entry is only proposed where the named Class.Method is in that index. Guardrail gaps checked by grep over `.agents/20-guardrails/**`.

Verdict legend: **B** = behaviour entry (proven), **BL** = backlog item (true/wanted, no proving test found), **R** = rule not in guardrails, **drop** = archived (implemented history, superseded, process, SC metrics, or contradicted by later spec).

---

## 1. Coverage table

| Folder | Statements | B | BL | R | drop |
|---|---|---|---|---|---|
| 021.1 | 1 (whole doc) | 0 | 0 | 0 | 1 |
| 021.2 | 1 (whole doc) | 0 | 0 | 1 | 0 (rest drop) |
| 022 | 29 | 11 | 5 | 2 | 11 |
| 023 | 43 | 9 | 4 | 1 | 29 |
| 023.5 | 1 | 0 | 0 | 0 | 1 |
| 024 | 62 | 12 | 3 | 0 | 47 |
| 025 | 19 | 2 | 2 | 1 | 14 |
| 025.1 | 17 | 0 | 0 | 0 | 17 |
| 028 | 31 | 3 | 1 | 1 | 26 |
| 028.1 | 19 | 1 | 1 | 0 | 17 |
| 028.2 | 14 | 7 | 0 | 0 | 7 |
| 029 | 61 | 9 | 3 | 0 | 49 |
| 030 | 35 | 4 | 0 | 1 | 30 |
| 031 | 1 (D1-D12) | 0 | 0 | 0 | 1 |
| 032 | 21 | 2 | 0 | 0 | 19 |
| 033 | 19 | 4 | 1 | 0 | 14 |
| 034 | 23 | 6 | 0 | 0 | 17 |
| 035 | 39 | 8 | 2 | 0 | 29 |
| 036 | 14 | 6 | 0 | 0 | 8 |
| 037 | 24 | 3 | 1 | 0 | 20 |
| 038 | 26 | 4 | 0 | 0 | 22 |
| 039 | 24 | 9 | 1 | 0 | 14 |
| **Total** | **~564** | **100** (folded into 60 entries) | **24** | **7** | **~433** |

B-entries below fold several FRs into one entry where the same test proves them, so 60 entries are proposed.

---

## 2. Statement table (per folder, FR level, summarised)

### 021.1-simulated-infrastructure (design analysis)
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| spec.md:1-end | Option A polymorphic endpoint config, Infrastructure.Simulated assembly, interface map | drop | implemented; `src/DevOpsMigrationPlatform.Infrastructure.Simulated` exists; history | archived |

### 021.2-separation-of-concerns
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| spec.md:68 | CLI must not reference Infrastructure.Agent / ControlPlane / connectors | R (check) | architecture-boundaries.md covers CLI read-only; project-reference list not stated as a rule | R-CLI-501 |
| spec.md:135-137 | Test projects must not reference across component boundaries | drop | "current violation" wording; superseded by tests/AGENTS.md layering | archived |
| rest | Abstractions folder layout | drop | history/design | archived |

### 022-workitem-field-mapping
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| spec.md:383 FR-001 | FieldTransform tool is a singleton | B | FieldTransformToolLifetimeTests.FieldTransformTool_IsRegisteredAsSingleton | B-MOD-501 |
| :384 FR-002 | 14 transform types | B (per type) | CopyField/CopyFieldBatch/SetField/MapValue/MergeFields/CalculateField/ClearField/ExcludeField/Regex/ConditionalField/ConditionalTag/FieldToTag/MergeToTag/TreeToTag *Tests exist | B-MOD-502 |
| :385-386 FR-003/004 | Ordered groups, applyTo filter, output chains | B | FieldTransformPipelineTests.Execute_GroupsExecuteInOrder_OutputFeedsNextTransform; Execute_WithApplyToFilter_SkipsNonMatchingType | B-MOD-503 |
| :387 FR-005 | Pure transform, no I/O | R | module-rules.md:49 says stateless singleton but not "no I/O" for tools; taxonomy-naming.md:46 (ADR-0026) covers tools "no package/target I/O" | merge -> existing guardrail taxonomy-naming.md:46 |
| :388 FR-006 | extensions reference tool by name | drop | config shape superseded by data/processing anatomy (SchemaGeneratorHostTests.RunAsync_GeneratedSchema_UsesSelectionDataProcessingAnatomy) | archived |
| :389 FR-007 | enabled at tool/group/transform level | B | FieldTransformPipelineTests.Execute_WithDisabledGroup_SkipsGroup; Execute_WithDisabledTransform_SkipsTransform; FieldTransformToolTests.IsEnabledForPhase_WhenDisabled_ReturnsFalse | B-MOD-504 |
| :390 FR-008 | Validate config at startup, reject unknown types | B | FieldTransformOptionsValidatorTests.Validate_UnknownTransformType_Fails; Validate_MultipleRuleErrors_ReportsAll | B-MOD-505 |
| :391 FR-009 | Structured telemetry per transform execution | BL | MapValueTransformTests.Apply_GroupNameIsRecordedInAction proves action record, not telemetry emission | backlog |
| :392 FR-010 | CopyField defaultValue | B | CopyFieldTransformTests.Apply_WhenSourceFieldAbsent_UsesDefaultValue | B-MOD-506 |
| :393 FR-011 | MapValue preserves original + warns on miss | B | MapValueTransformTests.Apply_WhenValueNotFoundInMap_PreservesOriginalAndLogsWarning | B-MOD-507 |
| :394 FR-012 | ExcludeField removes field | B | ExcludeFieldTransformTests.Apply_WhenFieldExists_RemovesFieldFromDictionary | B-MOD-502 (folded) |
| :395/:401 FR-013/019 | Calculate: safe arithmetic only | B (partial) | CalculateFieldTransformTests.Apply_WithArithmeticExpression_ComputesResult; Apply_WhenEvaluatorThrows_ReturnsUnmodifiedFields. "No arbitrary code" restriction unproven | B-MOD-502; restriction -> backlog |
| :396 FR-014 | Regex pattern validated at load | B | RegexFieldTransformTests.Constructor_WithInvalidPattern_ThrowsArgumentException; FieldTransformOptionsValidatorTests.Validate_RuleWithInvalidPattern_Fails | B-MOD-505 |
| :397/:403 FR-015/021 | Transforms never target identity fields | B | FieldTransformFactoryTests.Create_WithIdentityFieldAsTargetField_ThrowsInvalidOperationException; FieldTransformOptionsValidatorTests.Validate_IdentityFieldAsTargetField_Fails | B-MOD-508 |
| :398 FR-016 | Stateless across revisions | B | FieldTransformToolTests.ApplyTransforms_IsStatelessAcrossInvocations | B-MOD-501 (folded) |
| :399 FR-017 | Phase declaration export/import/both, default import | B | ExportPhaseTransformDslTests.IsEnabledForPhase_WithEnabledExportConfiguration_ReturnsTrueForExport; ..._WithDisabledConfiguration_ReturnsFalseForExport | B-MOD-509 |
| :400 FR-018 | Regex per-pattern timeout 1s | BL | no timeout test found | backlog |
| :401 FR-019 | Restricted expression grammar | BL | no test for rejection of non-arithmetic tokens | backlog |
| :402 FR-020 | validate callable from prepare: resolves field refs | B | FieldTransformValidatorTests.ValidateAsync_WithProviderFactory_WhenFieldMissing_ReturnsErrorEntry; WorkItemsModulePrepareTests.PrepareAsync_WritesFieldTransformFinding_WhenConfiguredFieldIsMissingFromExportedRevisions | B-MOD-510 |
| :403 FR-021 | Transforms run before identity mapping | BL | ordering not asserted by a test | backlog |
| :404 FR-022 | Tag separator "; " + dedupe | B | FieldTransformPipelineTests.Execute_WithTagTransform_DeduplicatesTags; MergeToTagTransformTests.Apply_DeduplicatesTagsCaseInsensitively | B-MOD-511 |
| :405 FR-023 | Warn > 100 transforms | B | FieldTransformToolTests.Constructor_WhenMoreThan100Transforms_LogsWarning | B-MOD-512 |
| :406 FR-024 | Removing/renaming transform type needs ConfigVersion bump | R | configuration-rules.md:25 covers ConfigVersion check, not the bump obligation | R-MOD-501 |
| :419-423 SC-001..005 | outcome metrics | drop | SCs are delivery metrics, not behaviour | archived |
| tasks/plan/research/data-model/quickstart/discrepancies | implementation history | drop | | archived |

### 023-workitems-nodestructure-tool
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| :426/:487 FR-001/018 | `NodeStructure` tool keyed entry | drop | renamed NodeTranslation tool; superseded by 024/038 | archived |
| :428-436 FR-002/003/004/004b | Area/Iteration regex mappings, first match wins, case-insensitive, trimmed | B | NodeTranslationToolTests.TranslatePath_WhenRuleMatches_ReturnsRemappedPath; _FirstMatchingRuleWins; _MatchingIsCaseInsensitive; _WhitespaceTrimmedBeforeProcessing; _WhenRuleMatchesWithCaptureGroups_AppliesReplacement | B-MOD-513 |
| :434 FR-004a | ReDoS: NonBacktracking regex | B (partial) + R | NodeTranslationOptionsValidatorTests.Validate_AreaPathMapping_LookbehindPatternRejectedByRuntimeOptions_Fails proves runtime options reject; no guardrail on user regex safety | B-MOD-513; R-MOD-502 |
| :438 FR-005 | No match -> auto-swap source project name | B | NodeTranslationToolTests.TranslatePath_WhenNoRuleMatches_AutoSwapsProjectName | B-MOD-514 |
| :440-444 FR-006/007/008 | AutoCreate, idempotent, ancestors root->leaf | B | AzureDevOpsNodeCreatorTests.EnsureExistsAsync_AreaPath_CreatesMissingHierarchyWithClassificationNodesApi; TfsNodeCreatorTests.EnsureExistsAsync_AreaPath_CreatesMissingHierarchy; NodeReadinessOrchestratorTests.ExecuteAsync_WhenResumeAndRepeatedReferencedPaths_DoesNotAttemptDuplicatePathCreation | B-MOD-515 |
| :446-450 FR-009/010/011 | Skip flags; else fail with descriptive error | B (skip) / BL (error text) | WorkItemResolutionProcessorTests.ProcessAsync_WhenAreaPathIsExternalAndSkipEnabled_SkipsRevisionBeforeFieldReplay; NodeReadinessOrchestratorTests.ExecuteAsync_ReferencedPaths_WithExternalAreaAndSkipEnabled_SkipsNodeCreation. Iteration skip flag and error contents unproven | B-MOD-516; backlog |
| :452-456 FR-012/013/014 | Language override root segment, before mapping | B | NodeTranslationToolTests.TranslatePath_AreaLanguageOverride_NormalisesLocalisedRootThenAutoSwaps; _IterationLanguageOverride_NormalisesLocalisedRootThenAutoSwaps | B-MOD-517 |
| :458-483 FR-015/016/016a | ReplicateSourceTree from source-tree.json, one node at a time, checkpointed | B | NodeEnsurerTests.ReplicateSourceTreeAsync_ResumesAndSkipsAlreadyReplicatedNodes; NodeReadinessOrchestratorTests.ExecuteAsync_CreatedNodePaths_ArePersistedAndSkippedOnNextRun | B-MOD-518 |
| :460/:510 FR-015a/028 | Export always writes Nodes/source-tree.json | B | ClassificationTreeCaptureTests.CaptureAsync_WritesArtifactWithAreaAndIterationNodes | B-MOD-519 |
| :472/:512 FR-015b/029 | Export writes referenced-paths.json (in-memory set) | BL + note | TeamsModuleTests.ExportAsync_RecordsAreaAndIterationPaths_WhenNodeTranslationExtensionEnabled proves Teams side only; WorkItems export side no test found. In-memory set conflicts with "stream, never materialize" only if unbounded (distinct paths bounded) | backlog |
| :485 FR-017 | Injectable INodeStructureTool | drop | INodeEnsurer/INodeStructureTool replaced (038 FR-008) | archived |
| :489 FR-019 | Path values logged under DataClassification.Customer | BL | no test | backlog |
| :491 FR-020 | Paths written verbatim at export | drop | implied by Source->Files; no separate entry | archived |
| :493 FR-021 | ValidateAsync reports distinct unmapped paths | B | NodeTranslationValidatorTests.ValidateAsync_ExternalPath_ReportsUnanchored; _MultipleExternalPaths_AllReported | B-MOD-520 |
| :498 FR-022 | Retry node creation on transient failures | drop | covered by connector-rules.md:21 retry rule | merge -> guardrail |
| :500 FR-023 | Enabled flag | B | NodeTranslationToolTests.IsEnabled_ReturnsFalse_WhenToolConfiguredAsDisabled | B-MOD-513 (folded) |
| :502 FR-024 | Pre-collect all paths before revisions | B | WorkItemsModuleImportTests.ImportAsync_DispatchesNodeReadinessBeforeRevisionReplay | B-MOD-521 |
| :504 FR-025 | External path marked external | B | NodeTranslationToolTests.TranslatePath_WhenPathFromOtherProject_MarksAsExternal | B-MOD-514 (folded) |
| :506 FR-026 | Iteration dates set on create | B | NodeEnsurerTests.ReplicateSourceTreeAsync_SetsIterationDatesWhenProvided; _SetIterationDatesFails_LogsWarningAndContinues | B-MOD-518 (folded) |
| :508 FR-027 | Glob filters deferred | drop | deferral note | archived |
| SC-001..010 | outcomes | drop | duplicates of FRs | archived |

### 023.5-tfsmigrationagent-architectural-consistency
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| spec.md whole | TFS agent project, net481 CP client, capability routing, C1-C4 caveats | drop | implemented (TfsJobAgentWorkerTests.Capabilities_ReturnsTfs); C1-C4 covered by runtime-compatibility-net10-net481.md and Constitution 10 | archived |

### 024-teams-module
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| :518/:533/:555 FR-I01/N01/001 | Identities/Nodes/Teams modules implement IModule | drop | structural; covered by module-rules.md | archived |
| :519/:534/:556 FR-I02/N02/002 | No DependsOn; operator controls order | drop | contradicted: JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_ImportPhase_WorkItemsDependsOnIdentitiesAndNodes (029 FR-021, 028.2) | archived |
| :520 FR-I03 | Export identities to descriptors.jsonl | B | IdentitiesModuleTests.ExportAsync_WritesDescriptorsJsonl_WhenIdentitiesExist | B-MOD-522 |
| :521-522 FR-I04/I05 | Import loads mapping.json; resolution order explicit -> UPN -> display name | B | IdentitiesModuleTests.ImportAsync_AppliesMapping_WhenBothDescriptorsAndMappingPresent; IdentityTranslationToolPurityTests.Translate_ExplicitOverride_WinsOverPreparedAndDefault; Translate_PreparedMatch_UsedWhenNoOverride; Translate_Unresolved_FallsBackToConfiguredDefault | B-MOD-523 |
| :523 FR-I06 | IIdentityMappingService singleton | drop | DI detail; renamed (038 FR-016) | archived |
| :524 FR-I07 / :539 FR-N07 / :567 FR-013 | ValidateAsync checks artefacts exist and parse | B | IdentitiesModuleTests.ValidateAsync_AddsError_WhenDescriptorsFileMissing; NodesModuleTests.ValidateAsync_AddsError_WhenSourceTreeJsonMissing; TeamsModuleTests.ValidateAsync_AddsError_WhenTeamJsonIsMalformed | B-MOD-524 |
| :525/:540/:564 FR-I08/N08/010 | Named cursor files under .migration/Checkpoints | drop | superseded by action-qualified project-scoped cursors (033) | archived |
| :526/:541/:566 FR-I09/N09/012 | All three connectors | drop | Constitution 10 | merge -> CON |
| :527/:544/:574 FR-I10/N12/020 | Simulated deterministic data | B | SimulatedIdentitySourceTests.EnumerateIdentitiesAsync_ReturnsDeterministicIdentities; SimulatedTeamSourceTests.EnumerateTeamsAsync_ReturnsDeterministicTeams | B-CNX-501 |
| :528/:538/:568 FR-I11/N06/014 | Import idempotent | B (nodes) | NodeReadinessOrchestratorTests.ExecuteAsync_CreatedNodePaths_ArePersistedAndSkippedOnNextRun; teams idempotency not proven | B-MOD-518; teams -> backlog |
| :529 FR-I12 | Resolve before import -> InvalidOperationException | drop | contradicted: IdentitiesModuleTests.ImportAsync_CompletesWithoutThrowing_WhenMappingJsonAbsent; resolution moved to prepare | archived |
| :535 FR-N03 | Export source-tree.json via IClassificationTreeReader | B | ClassificationTreeCaptureTests.CaptureAsync_WritesArtifactWithAreaAndIterationNodes | B-MOD-519 |
| :536 FR-N04 | Replicate and/or referenced modes | B | NodesModuleTests.ImportAsync_CallsReplicateSourceTree_WhenOptionEnabled; NodeReadinessOrchestratorTests.ExecuteAsync_ReferencedPaths_EnsuresTranslatedAreaAndIterationPaths | B-MOD-518 |
| :537 FR-N05 / :551 FR-W04 | Translate before creating nodes | B | NodeReadinessOrchestratorTests.ExecuteAsync_ReferencedPaths_TranslatesBeforeCreatingNodes | B-MOD-521 |
| :542 FR-N10 | Normalise localised root names | B | NodeTranslationToolTests.TranslatePath_AreaLanguageOverride_NormalisesLocalisedRootThenAutoSwaps | B-MOD-517 |
| :543 FR-N11 / :548-550 FR-W01..W03 | ReferencedPathTracker; WorkItems NodeStructure extension records all revisions | BL | no WorkItems-side test found | backlog |
| :558 FR-004 | Five extensions independently enabled | B | ModuleOptionsConfigurationTests.TeamsModuleOptions_CanDisableIndividualExtensions | B-MOD-525 |
| :559/:571 FR-005/017 | Teams translate paths; disabled -> pass-through | B | TeamsModuleTests.ImportAsync_TranslatesIterationPaths_ViaNodeTranslationTool; ImportAsync_AssignsIterations_WithPathPassThrough_WhenNoTranslationTool | B-MOD-526 |
| :560 FR-006 | TeamSettings capture/restore | B (export) | TeamExtensionParityTests.TeamsCorePipeline_WhenSettingsReturned_WritesSettingsJsonByteForByte | B-MOD-527 |
| :561 FR-007 | TeamMembers via identity mapping | B | TeamsModuleTests.ImportAsync_AddsMembersWithIdentityMapping; ImportTeam_SkipsMember_WhenIdentityResolvesToDefault_GAP006 | B-MOD-528 |
| :562 FR-008 | Capacity per iteration | B | TeamsModuleTests.ImportAsync_SetsCapacity_ForEachIteration; TeamExportCapacityTests.CapacityExtension_WhenCapacityEnabled_WritesCapacityToSeparateArtifact | B-MOD-529 |
| :563 FR-009 | Teams/{slug}/team.json via IArtefactStore | B + correct | TeamsModuleTests.ExportAsync_WritesTeamJson_PerTeam; IArtefactStore -> IPackageAccess | B-MOD-530 |
| :565 FR-011 | scope teams/all + filter | B | TeamsModuleTests.ExportAsync_AppliesFilter_WhenScopeIsTeams; ModuleOptionsConfigurationTests.TeamsModuleOptions_DefaultScope_IsAll | B-MOD-530 (folded) |
| :569 FR-015 | Fixed extension order | BL | no ordering test | backlog |
| :570 FR-016 | Default team mapped to target default | BL (partial) | TeamsModuleTests.ImportTeam_LogsStructuredWarning_ForDefaultTeam_GAP004 proves warning only | backlog |
| :572 FR-018 | Retry policy | drop | connector-rules.md:21 | merge -> guardrail |
| :573 FR-019 | per-team per-extension cursor | drop | not implemented as stated; superseded by 033 | archived |
| SC-I/N/001..007 | outcomes | drop | | archived |

### 025-agent-config-package
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| :262 FR-001 | CLI writes migration-config.json | drop | superseded by 025.1 (agent materialises config from Job payload) | archived |
| :263-264 FR-002/003 | Agent reads config, per-job scope | B | ToolOptionsConfigurationTests.FieldTransformToolServices_BindOptions_FromCurrentPackageConfigAccessor; CurrentRuntimeContextAccessorsTests.CurrentPackageConfigAccessor_SetThenClear_ExposesOnlyActiveConfiguration | B-AGT-501 |
| :265 FR-004 | MigrationJob minimal pointer | drop | superseded by 025.1 single Job carrying config payload | archived |
| :266 FR-005 | Absent config -> fail job | B | JobAgentWorkerDispatchTests.OnJobAsync_WhenConfigAbsent_SignalsFailTerminal; OnJobAsync_WhenConfigAbsent_DoesNotExecuteModules | B-AGT-502 |
| :267 FR-006 | Unparseable config -> fail | BL | no test found | backlog |
| :268/:273 FR-007/012 | Atomic write+submit; no silent overwrite | drop | CLI no longer writes package (Constitution 2) | archived |
| :269/:271 FR-008/010 | IPackageConfigStore; PackagePaths constant | drop | superseded by IPackageAccess (034) | archived |
| :272 FR-011 | Package containing credentials must be access-protected | R (check) | security-rules.md:5 covers secrets generally; package-at-rest protection not stated | R-PKG-501 |
| :274 FR-013 | TFS agent reads same config | B | TfsJobAgentWorkerTests.PackageMigrationConfigLoader_LoadAsync_EmitsConfigReadSpan_Net481 | B-AGT-501 (folded) |
| :275 FR-014 | Config store O-1/O-3 telemetry | BL | only span test on net481 above | backlog |
| SC-001..005 | | drop | | archived |

### 025.1-fold-to-job
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001..011, scenarios 1-6 | Single Job class, flush before signal, test storage env var, CP host semaphore | drop | implemented history; test-harness details belong to tests/AGENTS.md; flush-before-signal has no named test found -> not proposed | archived |

### 028-ioptions-schema-gen
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| :219-221 FR-001..003 | IConfigSection, schema registry from DI | drop | mechanism; configuration-rules.md:7 | merge -> guardrail |
| :222 FR-004 | Polymorphic endpoints as discriminated unions | BL | no test | backlog |
| :223-224 FR-005/006 | Schema committed, CI drift check | drop | build/process | archived (speckit/CI) |
| :226 FR-006b / SC-010 | Validate migration.json against schema; unknown key fails with JSON path | B | SchemaValidationObservabilityTests.Validate_WithUnknownKey_LogsErrorWithJsonPathAndConstraint; Validate_WithMissingRequired_LogsErrorWithJsonPath | B-CLI-501 |
| :227 FR-006c | Absent schema -> skip | B | SchemaValidationObservabilityTests.Validate_WithAbsentSchema_ReturnsEmptyList | B-CLI-502 |
| :228-230 FR-007..009 | Own options slice; IAgentJobContext read-only | drop | already in configuration-rules.md / module-rules.md:10 | merge -> guardrail |
| :236 FR-015 | Duplicate section path fails schema gen | B (correct) | SchemaGeneratorHostTests.RunAsync_DuplicateSectionPath_LogsErrorNotInformation (test proves error log; spec says "fail") | B-CLI-503 |
| :232 FR-011 | Wrong section path -> startup failure | R | not in guardrails as stated | R-AGT-501 |
| :231,:233-235,:237 | endpoint-info, incremental migration, net481, connector refs, delete MigrationOptions | drop | history | archived |
| SC-001..012 | | drop | | archived |

### 028.1-task-bootstrap
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001..003 | Build plan then push task list before progress | B | JobAgentWorkerDispatchTests.OnJobAsync_Dependencies_EmitsJobReadyAfterPushingTaskList | B-AGT-503 |
| FR-004/005/010/013 | ProgressEvent carries TaskId/TaskStatus | drop | ADR-0020 unified worker-event channel replaces ProgressEvent push path | archived |
| FR-006/007/011/012 | CP persists list; bootstrap; tolerate unknown TaskId | BL | InMemoryJobTaskStoreTests.UpdateTask_UnknownTaskId_OtherTasksUnchanged proves tolerance; endpoint names (`/bootstrap`) must be re-checked vs ADR-0020 | backlog |
| FR-008/009 | KnownTotal, resume marks Skipped | drop | superseded by 028.2 plan resume | archived |
| SC | | drop | | archived |

### 028.2-job-execution-by-task
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001/002 | Tasks carry DependsOn from module declarations | B | JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_ImportPhase_WorkItemsDependsOnIdentitiesAndNodes; BuildPlanAsync_DependencyOnDisabledModule_DependencyOmittedFromTask | B-AGT-504 |
| FR-003 | Circular dependency throws | B | JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_CircularDependency_ThrowsInvalidOperationException | B-AGT-505 |
| FR-006 | Tier tasks run concurrently | B | JobPlanOrchestratorTests.ExportAsync_AllModulesEnabled_RunsConcurrently | B-AGT-506 |
| FR-007 | Failed/skipped dependency -> dependent skipped | B | JobPlanOrchestratorTests.ImportAsync_IdentitiesFails_WorkItemsSkipped; DispatchTasksAsync_SkippedDependency_SkipsDependentTaskWithoutInvokingHandler | B-AGT-507 |
| FR-008/009 | Plan persisted per transition; Running reset to Pending on load | B | JobPlanOrchestratorTests.DispatchTasksAsync_WithPackageBoundary_PersistsPlanViaPackageMeta; LoadOrResetAsync_RunningTasksAreResetToPending; ExportAsync_PartialResume_OnlyPendingTaskExecuted | B-AGT-508 |
| FR-010 | ForceFresh deletes plan | B | JobPlanOrchestratorTests.ExportAsync_ForceFresh_DeletesPlanAndRebuildsWithAllTasksPending_AllModulesCalled | B-AGT-509 |
| FR-012 | Sibling failure does not cancel siblings | B | JobPlanOrchestratorTests.ImportAsync_FailedTaskDoesNotCancelSiblings | B-AGT-510 |
| FR-004/005/011/013/014 | constants, interface names, refactor, TFS plan file | drop | naming/history (IJobPlanExecutor now JobPlanOrchestrator) | archived |

### 029-import-workitems-attachments-nodes
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-P01..P09 | Prepare per module, reports, blocking rules | B (merged with 035) | see 035 rows | B-MOD-531..533 |
| FR-001..005 | Nodes import modes, idempotent, validate missing tree | B | NodesModuleTests.ValidateAsync_AddsError_WhenSourceTreeJsonMissing (+ 024 rows) | B-MOD-518/524 |
| FR-006/007 | Lexicographic date/revision folder order, no sort | B | StreamingImportReplayTests.ImportAsync_ProcessesEachRevision_InLexicographicFolderOrder; ImportAsync_EnumeratesOnceSteaming_WhenManyRevisionFolders | B-MOD-534 |
| FR-008/013 | Staged revision processing; cursor per stage; resume from next stage | B | WorkItemResolutionProcessorTests.ProcessAsync_WhenResumingFromAppliedLinks_SkipsCreatedOrUpdatedAndAppliedFields; ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageAppliedLinks_ResumesAtUploadedAttachments | B-MOD-535 |
| FR-009 | idmap reuse, no duplicate | B | WorkItemResolutionProcessorTests.ProcessAsync_WhenWorkItemAlreadyMapped_DoesNotCreateDuplicate; ProcessAsync_WhenWorkItemNotMapped_CreatesNewWorkItem | B-MOD-536 |
| FR-010 | Identity fields resolved before write | B | WorkItemResolutionProcessorTests.ProcessAsync_WhenIdentityFieldPresent_ResolvesViaIdentityMappingService | B-MOD-537 |
| FR-012 | No duplicate links | BL | WorkItemResolutionProcessorTests.ProcessAsync_LinksAlwaysApplied_StageB proves application, not dedupe | backlog |
| FR-014 | Warning on zero items | drop | observability-requirements.md:36 | merge -> guardrail |
| FR-015/018 | Attachment idmap check + persist after upload | B | AttachmentReplayServiceTests.ReplayAsync_UploadsUnmappedAttachment_AndPersistsMapping | B-MOD-538 |
| FR-016 | Stream attachment binaries | drop | Constitution 4 | merge -> CON |
| FR-017 | Missing binary -> warn, continue | B | AttachmentReplayServiceTests.ReplayAsync_WhenAttachmentBinaryNotInEnumeratedSet_SkipsUpload | B-MOD-538 (folded) |
| FR-019/028/029 | Embedded images exported and replayed with URL rewrite | B | EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_WhenAdoImageUrl_DownloadsAndRewritesSrc; ImportEmbeddedImagesTests.ProcessAsync_UploadsImageAndRewritesUrl_WhenEmbeddedImagesExtensionEnabled | B-MOD-539 |
| FR-020 | Attachments disabled -> stage skipped | B | WorkItemsModuleImportTests.ImportAsync_WhenReplayLeversDisableAttachmentsAndImages_PassesDisabledExtensionsToProcessor | B-MOD-540 |
| FR-021/022 | WorkItems depends on Identities+Nodes; failure blocks | B | (028.2 rows) | B-AGT-504/507 |
| FR-023 | Import runs prepare first | B | JobAgentWorkerDispatchTests.OnJobAsync_Import_RunsPrepareBeforeImportPhaseExecution | B-AGT-511 |
| FR-025/026 | ADO attachments + classification nodes | B | AzureDevOpsNodeCreatorTests.EnsureExistsAsync_IterationPath_CreatesMissingHierarchyWithClassificationNodesApi | B-MOD-515 |
| FR-027 | TFS source-only | drop | contradicted by TfsNodeCreatorTests (TFS creates nodes) and Constitution 10 | archived |
| FR-030/031 | Rewrite _workitems hyperlinks | BL | no test | backlog |
| FR-032/033 | WorkItemTypeMappings, type change | B (partial) | WorkItemTypeValidatorTests.EvaluateAsync_UsesMappedTargetType_WhenFieldTransformMapValueConfigured; type change unproven | B-MOD-532; type change -> backlog |
| FR-034..039 | Validate types, migration comment, revision history, MaxGracefulFailures | drop | 035 FR-028 explicitly removed comment/history from scope; MaxGracefulFailures no test | archived (MaxGraceful -> backlog if wanted, open Q) |
| FR-040 | Polly retry | drop | connector-rules.md:21 | merge |
| FR-041..043 | FieldTransform in Stage B; failure halts | B (disabled path) | WorkItemsModuleImportTests.ImportAsync_WhenFieldTransformToolDisabledForImport_DoesNotThrow; halt-on-failure unproven | backlog (halt) |
| FR-024 | Simulated proves all | drop | Constitution 10 | merge |
| SC | | drop | | archived |

### 030-module-analiser-refactor
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001..007 | InventoryAsync per module, legacy modules removed | drop | superseded by 032 CaptureAsync | archived |
| FR-008/017/023 | IAnalyser reads artefacts only | R | not in guardrails | R-AGT-502 |
| FR-009/010/013 | DependencyAnalyser fan-in, writes analysis/dependencies.csv | B | DependencyAnalyserTests.AnalyseAsync_WritesAnalysisDependenciesCsvAndMmd | B-AGT-512 |
| FR-018 | Zero-output analyser warns | B | DependencyAnalyserTests.AnalyseAsync_LogsWarningWhenNoDependencyRows; InventoryAnalyserTests.AnalyseAsync_LogsWarningsForMissingModuleFilesAndZeroTotals | B-AGT-513 |
| FR-026 | Context resolution order endpoint-pair > organisations > base | B | JobExecutionPlanBuilderContextResolutionTests.ResolveAnalyseContextForAnalyser_WhenBothInterfacesImplemented_PrefersEndpointPair | B-AGT-514 |
| FR-027 | InventoryAnalyser consolidates module inventories | B | InventoryAnalyserTests.AnalyseAsync_WritesRootInventoryArtefactsWithContent | B-AGT-515 |
| FR-011/012/014/015/016/019..022/024/025 | plan builder, phases, naming, O-1..O-4 | drop | history; observability-requirements cover O-1..O-4 | archived |
| SC | | drop | | archived |

### 031-platform-metrics-unification
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| D1-D12, naming mapping | IPlatformMetrics, metric renames; D12 no high-cardinality tags | drop | D12 covered by observability-requirements.md:12; rest history | archived |

### 032-icapture-interface
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-005/006/015 | Capture tasks dispatched by handler name | B | JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_WorkitemsId_RoutesToWorkitemsHandler; DispatchTasksAsync_CaptureTask_NoMatchingHandler_LogsErrorAndFailsTask | B-AGT-516 |
| FR-007 | DependencyCapture writes per-project csv | B | DependencyAnalyserTests.DependencyCapture_WritesPerProjectCsvThatDependencyAnalyserConsumes | B-AGT-512 (folded) |
| rest + SC | renames, deletions, counts | drop | history | archived |

### 033-runtime-state-categories
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001..003/014 | Four state categories; scope precedence project->org->package | B (partial) | LegacyCheckpointPrecedenceTests.ReadCursorAsync_ProjectScopedPrecedesLegacyRoot; org-level precedence unproven | B-PKG-501; rest backlog |
| FR-004/011 | Run-scoped audit never used for resume | B | RunScopeAuthorityGuardTests.IsRunScopedPath_WhenRunFolderPath_ReturnsTrue; architecture-boundaries.md:35 rule already exists | B-PKG-502 |
| FR-005/006/007 | Action-qualified cursor identity | B | MultiRunAuthorityIsolationTests.ActionQualifiedCursors_DoNotCollideAcrossExportAndImport; InventoryCompatibilitySemanticsTests.InventoryCursorIdentity_UsesActionQualifiedNamespace | B-PKG-503 |
| FR-009/013 | Persist at batch boundary or interval | B | RuntimeStateProgressTests.ShouldPersist_WhenProcessedSincePersist_ReachesBatchThreshold; ShouldPersist_WhenMaximumIntervalElapsed | B-PKG-504 |
| FR-008/010/012 + SC | progress granularity, docs alignment | drop | vague/process | archived |

### 034-package-manager-adoption
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001/008 | IPackageAccess sole boundary | drop | already guardrail (package-rules) / known drift item | merge -> guardrail |
| FR-003 | Lexicographic streaming enumerate | B | PackageBoundaryTests.EnumerateAsync_YieldsLexicographicStoreEntries | B-PKG-505 |
| FR-005 | Fail fast on missing context | B | PackageBoundaryErrorContractTests.RequestAsync_NoActiveStore_ThrowsPackageOperationExceptionWithStableCode; AppendLogAsync_MissingRunId_ThrowsPackageValidationExceptionWithStableCode | B-PKG-506 |
| FR-007 | Connector parity | B | PackageBoundaryConnectorParityTests.ReadCursorAsync_UsesEquivalentPackageBoundarySemantics_ForTeamFoundationServer (and _ForSimulated, _ForAzureDevOpsServices) | B-PKG-507 |
| FR-009 | Run-log routing | B | PackageBoundaryTests.AppendLogAsync_AppendsToRunStream | B-PKG-508 |
| FR-010 | Telemetry per op | B | PackageBoundaryObservabilityTests.PersistMetaAsync_EmitsSpanMetricAndStructuredLogFields | B-PKG-509 |
| FR-015 | Reject absolute/escaping paths | B (indirect) | PackageBoundaryAdoptionAuditTests.BoundaryOperations_OnlyWriteRouterResolvedPaths; no direct "rejects ../" test -> flag | B-PKG-510 (open Q) |
| FR-017 | Config loader via IPackageAccess only | B | PackageMigrationConfigLoaderTests.LoadAsync_WhenPackageBoundaryAvailable_ReadsViaPackageBoundary; LegacyStateResumeCompatibilityTests.ReadCursorAsync_WhenPackageBoundaryMisses_DoesNotFallBackToLegacyStateStorePath | B-PKG-511 |
| FR-018 | Contracts in Abstractions.Agent | drop | structural; PackageBoundaryAbstractionsPlacementTests exists; belongs as S- seam in other reconcile | merge -> S- (other agent) |
| FR-002/004/006/011..014/016 + SC | | drop | | archived |

### 035-workitem-import-support
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001/002 | Prepare writes readiness reports | B | WorkItemsModulePrepareTests.PrepareAsync_WritesResolvedReport_WhenRevisionArtefactsArePresent; NodesPrepareValidationTests.PrepareAsync_ValidSourceTree_ReportsResolvedNodesAndNoFindings | B-MOD-531 |
| FR-003 | Missing node paths block | B | NodePathValidatorTests.EvaluateAsync_ReturnsBlockingFindings_WhenDistinctPathsAreMissingOnTarget | B-MOD-533 |
| FR-004 | Unsupported WIT blocks | B (partial) | WorkItemTypeValidatorTests.EvaluateAsync_UsesMappedTargetType_WhenFieldTransformMapValueConfigured | B-MOD-532 |
| FR-005 | Unresolved identities warn, not block | B | IdentityMappingValidatorTests.EvaluateAsync_ReturnsWarningFindings_WhenIdentityMappingServiceLeavesEntriesUnresolved; PrepareFeaturesDslTests.Prepare_UnresolvedIdentities_CompletesWithWarningTelemetry_ForSimulated | B-MOD-541 |
| FR-005b/c | Missing attachment/image binaries block | B | WorkItemsModulePrepareTests.PrepareAsync_WritesBlockingFindings_WhenAttachmentAndImageBinariesAreMissing | B-MOD-542 |
| FR-005d | FieldTransform refs exist | B | (022 FR-020) | B-MOD-510 |
| FR-005a | revision folders exist per item | BL | no test | backlog |
| FR-006/007 | Nodes ready before first revision | B | WorkItemsModuleImportTests.ImportAsync_DispatchesNodeReadinessBeforeRevisionReplay; ImportAsync_WithReplicateSourceTreeEnabled_ReplicatesSourceTreeBeforeRevisionReplay | B-MOD-521 |
| FR-009..012 | (dup of 029) | merge | | B-MOD-534..537 |
| FR-013 | Node translation before field transforms | BL | no ordering test | backlog |
| FR-015..021 | Replay levers | B | WorkItemsModuleImportTests.ImportAsync_WhenReplayLeversDisableAttachmentsAndImages_PassesDisabledExtensionsToProcessor; ImportEmbeddedImagesTests.ProcessAsync_SkipsUploadAndPreservesOriginalUrl_WhenEmbeddedImagesExtensionDisabled; WorkItemOptionsValidatorTests.Validate_RevisionReplayDisabledAndFieldTransformEnabled_Fails | B-MOD-540 |
| FR-025 | Import never consults source | B | StreamingImportReplayTests.ImportAsync_CallsOnlyTargetApi_NeverSourceApi | B-MOD-543 (also Constitution 1) |
| FR-008/014/022..024/026..028 + SC | | drop/merge | dups of 029/022, scope notes | archived |

### 036-test-project-lifecycle
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-002/004/005 | Create, then teardown even on failure | B | ProjectLifecycleServiceTests.ExecuteWithGuaranteedTeardownAsync_AttemptsTeardownWhenExecutionFails | B-CNX-502 |
| FR-006 | ADO + TFS support | B | AzureDevOpsProjectLifecycleServiceTests.CreateAndTeardown_ReturnSuccessfulLifecycleOutcomes; TfsProjectLifecycleServiceTests.CreateAndTeardown_ReturnSuccessfulOutcome | B-CNX-503 |
| FR-007 | Collision-resistant names | B | ProjectLifecycleNameGeneratorTests.Generate_CreatesCollisionResistantNamesAcrossParallelRuns | B-CNX-504 |
| FR-008 | Lifecycle record | B | ProjectLifecycleRecordTests.Record_AllowsBlockingReasonAndPartialCleanupDetails | B-CNX-505 |
| FR-009 | Never delete foreign projects | B | ProjectLifecycleServiceTests.TeardownAsync_BlocksForeignProjectDeletion | B-CNX-506 |
| FR-010 | Create failure explicit | B | AzureDevOpsProjectLifecycleServiceTests.Create_WhenProvisioningFails_ReturnsFailedRecordImmediately | B-CNX-507 |
| FR-001/003 + SC | | drop | | archived |

### 037-workitem-resolution-arch
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001/006 | Single resolution then create/update | B | (029 FR-009 tests) | B-MOD-536 |
| FR-005 | Persist provenance after decision | B | WorkItemResolutionStrategiesTests.ImportAsync_WritesProvenance_AfterNewWorkItemCreated | B-MOD-544 |
| FR-007 | Seeding strategies per connector | B | WorkItemResolutionStrategiesTests.ImportAsync_CallsSeedAsync_AndSkipsCreation_WhenTargetFieldStrategySeededMapping | B-MOD-544 (folded) |
| FR-010/011 | Mandatory orchestrator call-out sequence with markers | BL | no conformance test found | backlog |
| FR-002..004/008/009/012..014 + SC | | drop | architecture; seam belongs as S- (other agent) / Constitution 6 | archived |

### 038-close-dsl-gaps
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001..003 | UPN then display-name match, case-insensitive, NFC | B | UpnIdentityMatchingStrategyTests.Match_ExactUpn_CaseInsensitive_ReturnsSingleMatch; DisplayNameIdentityMatchingStrategyTests.Match_WhitespaceAndUnicodeNfc_AreNormalised; IdentitiesOrchestratorPrepareTests.PrepareAsync_AmbiguousDisplayName_LeavesUnresolved | B-MOD-545 |
| FR-005/019 | IIdentityAdapter x3 | B | SimulatedIdentityAdapterTests.FindByUpnAsync_ExactMatch_ReturnsTargetCandidate; TfsIdentityAdapterTests.FindByUpnAsync_ReturnsEmpty_AndLogsWarning | B-CNX-508 (open Q: TFS returns empty = stub vs Constitution 10) |
| FR-009..011 | Untranslatable team paths skipped with warning; default-identity members skipped | B | TeamsModuleTests.ImportAsync_SkipsIteration_WhenPathUntranslatable_GAP005; ImportTeamAreaPaths_SkipsIncludedPath_WhenUntranslatable | B-MOD-546 |
| FR-007 | Nodes import Skipped when nothing to do | B | NodesModuleTests.ImportAsync_DoesNotCallEnsurer_WhenReplicateSourceTreeDisabled | B-MOD-518 (folded) |
| rest | gap log, renames, #if removal, Gherkin scenarios | drop | process/history; Reqnroll retired | archived |

### 039-team-board-settings
| Source | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| FR-001..005 | Export columns, swimlanes, card rules, backlogs, taskboard | B | BoardConfigTeamExtensionTests.Export_WhenBoardColumnsEnabled_WritesBoardConfigJson; Export_WhenSwimLanesExist_WritesBoardConfigWithSwimLanes; Export_WhenCardRulesExist_WritesCardRulesToBoardConfig; Export_WhenBacklogsExist_WritesBacklogMetadata; Export_WhenTaskboardColumnsExist_WritesTaskboardColumns | B-MOD-547 |
| FR-004 (visibility) | Backlog visibility flags not exported | B | BoardConfigTeamExtensionTests.Export_DoesNotWriteBacklogVisibilityFlags | B-MOD-547 (folded) |
| FR-007..011 | Import all five | B | BoardConfigTeamExtensionTests.Import_WhenReplaceMode_UpdatesBoardColumnsPerBoard; _UpdatesSwimLanesPerBoard; _UpdatesCardRulesPerBoard; _UpdatesTaskboardColumns | B-MOD-548 |
| FR-012 | Missing target board -> warn and continue | B | BoardConfigTeamExtensionTests.Import_WhenBoardAbsentFromTarget_LogsWarningAndContinuesOtherBoards | B-MOD-549 |
| FR-013 | Unknown target state -> warn, omit mapping | B | BoardConfigTeamExtensionTests.Import_WhenStateMappingReferencesAbsentTargetState_OmitsMappingAndContinues; BoardConfigMergeToolTests.FilterInvalidStateMappings_OmitsUnknownStates_AndReportsThem | B-MOD-550 |
| FR-014 / SC-005 | Independent enable per extension | B | BoardConfigTeamExtensionTests.Import_WhenColumnsDisabled_SkipsColumnUpdates; Export_WhenCardRulesDisabled_OmitsCardRules | B-MOD-551 |
| FR-015/018 | Capability declaration; TFS skips | B | BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport; ConnectorCapabilityTests.SimulatedAndAzureDevOpsConnectors_DeclareTeamAndCommentCapabilities | B-CNX-509 (open Q vs Constitution 10) |
| FR-016 | importMode replace/merge/skip | B | BoardConfigTeamExtensionTests.Import_WhenMergeMode_PreservesTargetOnlyColumns; Import_WhenSkipModeAndTargetHasConfig_SkipsAllUpdates; Import_WhenSkipModeAndTargetHasNoConfig_AppliesPackageAsReplace | B-MOD-552 |
| FR-017 | Missing target team -> skip | B | BoardConfigTeamExtensionTests.Import_WhenTargetEntityIdNull_ReturnsEarlyWithoutUpdates | B-MOD-549 (folded) |
| SC-004 | Idempotent replace | B | BoardConfigTeamExtensionTests.Import_WhenReplaceModeRunTwice_ProducesIdenticalTargetState | B-MOD-552 (folded) |
| FR-006 | Deterministic path keyed by team/board name | BL | no path-shape test | backlog |
| SC-001..003/006 | | drop | | archived |

---

## 3. Proposed entries

### docs/specs/modules/behaviour.md

### B-MOD-501: Field transform tool is a stateless singleton
The field transform tool is registered once and holds no state between revisions.
- Why: per-revision state would make replay order-dependent and break resume.
- Applies to: FieldTransform tool
- Checked by: test:FieldTransformToolLifetimeTests.FieldTransformTool_IsRegisteredAsSingleton; test:FieldTransformToolTests.ApplyTransforms_IsStatelessAcrossInvocations
- Source: specs/022-workitem-field-mapping/spec.md FR-001, FR-016
- See: B-MOD-503

### B-MOD-502: Field transform types apply their documented effect
Each transform type (CopyField, CopyFieldBatch, SetField, MapValue, MergeFields, CalculateField, ClearField, ExcludeField, RegexField, ConditionalField, ConditionalTag, FieldToTag, MergeToTag, TreeToTag) changes only its target field as configured.
- Why: operators rely on each type's documented effect to remap process templates.
- Applies to: FieldTransform tool
- Checked by: test:CopyFieldTransformTests.Apply_WhenSourceFieldExists_CopiesValueToTarget; test:ExcludeFieldTransformTests.Apply_WhenFieldExists_RemovesFieldFromDictionary; test:CalculateFieldTransformTests.Apply_WithArithmeticExpression_ComputesResult; test:TreeToTagTransformTests.Apply_SplitsPathSegmentsIntoTags
- Source: specs/022 FR-002, FR-012, FR-013
- See: B-MOD-503

### B-MOD-503: Transform groups run in order and chain output
Groups and the transforms inside them run in configured order, each receiving the previous output, and a group with `applyTo` runs only for listed work item types.
- Why: deterministic output for the same package and config.
- Applies to: FieldTransform tool
- Checked by: test:FieldTransformPipelineTests.Execute_GroupsExecuteInOrder_OutputFeedsNextTransform; test:FieldTransformPipelineTests.Execute_WithApplyToFilter_SkipsNonMatchingType
- Source: specs/022 FR-003, FR-004
- See: B-MOD-501

### B-MOD-504: Transforms can be disabled at tool, group and rule level
A disabled tool, group or rule is skipped without error.
- Why: operators toggle rules without deleting configuration.
- Applies to: FieldTransform tool
- Checked by: test:FieldTransformPipelineTests.Execute_WithDisabledGroup_SkipsGroup; test:FieldTransformPipelineTests.Execute_WithDisabledTransform_SkipsTransform; test:FieldTransformToolTests.IsEnabledForPhase_WhenDisabled_ReturnsFalse
- Source: specs/022 FR-007
- See: B-MOD-503

### B-MOD-505: Invalid transform configuration fails validation with every error listed
Unknown types, missing types and invalid regex patterns fail options validation, and all rule errors are reported together.
- Why: a run must not start on a configuration that would fail mid-import.
- Applies to: FieldTransform tool
- Checked by: test:FieldTransformOptionsValidatorTests.Validate_UnknownTransformType_Fails; test:FieldTransformOptionsValidatorTests.Validate_MultipleRuleErrors_ReportsAll; test:RegexFieldTransformTests.Constructor_WithInvalidPattern_ThrowsArgumentException
- Source: specs/022 FR-008, FR-014
- See: R-AGT-501

### B-MOD-506: CopyField uses its default when the source field is absent
CopyField writes `defaultValue` when the source field is missing and copies an empty string as-is.
- Why: absent and empty are different source states.
- Applies to: FieldTransform tool
- Checked by: test:CopyFieldTransformTests.Apply_WhenSourceFieldAbsent_UsesDefaultValue; test:CopyFieldTransformTests.Apply_WhenSourceFieldIsEmptyString_CopiesEmptyString_NotDefault
- Source: specs/022 FR-010
- See: B-MOD-502

### B-MOD-507: MapValue keeps the original value on a miss and warns
When no mapping matches, MapValue leaves the value unchanged and logs a warning.
- Why: unmapped values must be visible, not silently lost.
- Applies to: FieldTransform tool
- Checked by: test:MapValueTransformTests.Apply_WhenValueNotFoundInMap_PreservesOriginalAndLogsWarning
- Source: specs/022 FR-011
- See: B-MOD-502

### B-MOD-508: Transforms never target identity fields
A transform configured with an identity field as its target is rejected at creation and validation.
- Why: identity resolution belongs to the identity translation tool alone.
- Applies to: FieldTransform tool
- Checked by: test:FieldTransformFactoryTests.Create_WithIdentityFieldAsTargetField_ThrowsInvalidOperationException; test:FieldTransformOptionsValidatorTests.Validate_IdentityFieldAsTargetField_Fails
- Source: specs/022 FR-015, FR-021
- See: B-MOD-545

### B-MOD-509: Transforms declare the phase they run in
A transform runs only in its declared phase (export, import or both).
- Why: export-time transforms change the package and must be explicit.
- Applies to: FieldTransform tool
- Checked by: test:ExportPhaseTransformDslTests.IsEnabledForPhase_WithEnabledExportConfiguration_ReturnsTrueForExport; test:ExportPhaseTransformDslTests.IsEnabledForPhase_WithDisabledConfiguration_ReturnsFalseForExport
- Source: specs/022 FR-017
- See: B-MOD-504

### B-MOD-510: Prepare reports transform field references missing from the package
Prepare reports a finding for each configured transform field that no exported revision contains.
- Why: operators fix configuration before import writes anything.
- Applies to: WorkItems prepare, FieldTransform validator
- Checked by: test:FieldTransformValidatorTests.ValidateAsync_WithProviderFactory_WhenFieldMissing_ReturnsErrorEntry; test:WorkItemsModulePrepareTests.PrepareAsync_WritesFieldTransformFinding_WhenConfiguredFieldIsMissingFromExportedRevisions
- Source: specs/022 FR-020; specs/035 FR-005d
- See: B-MOD-531

### B-MOD-511: Tag transforms deduplicate tags case-insensitively
Tag-producing transforms append with the `"; "` separator and drop case-insensitive duplicates.
- Why: repeated runs must not grow the tag list.
- Applies to: ConditionalTag, FieldToTag, MergeToTag, TreeToTag
- Checked by: test:FieldTransformPipelineTests.Execute_WithTagTransform_DeduplicatesTags; test:MergeToTagTransformTests.Apply_DeduplicatesTagsCaseInsensitively; test:FieldToTagTransformTests.Apply_WhenTagsAlreadyExist_AppendsSeparated
- Source: specs/022 FR-022
- See: B-MOD-502

### B-MOD-512: More than 100 transforms logs a warning
The tool logs a configuration warning when the total transform count exceeds 100.
- Why: very large rule sets signal a configuration problem and slow import.
- Applies to: FieldTransform tool
- Checked by: test:FieldTransformToolTests.Constructor_WhenMoreThan100Transforms_LogsWarning
- Source: specs/022 FR-023
- See: B-MOD-505

### B-MOD-513: Node translation applies the first matching regex rule
Area and iteration paths are trimmed, matched case-insensitively against ordered rules, and the first match's replacement (with capture groups) is used.
- Why: predictable remapping of classification paths.
- Applies to: NodeTranslation tool
- Checked by: test:NodeTranslationToolTests.TranslatePath_FirstMatchingRuleWins; test:NodeTranslationToolTests.TranslatePath_MatchingIsCaseInsensitive; test:NodeTranslationToolTests.TranslatePath_WhitespaceTrimmedBeforeProcessing; test:NodeTranslationToolTests.TranslatePath_WhenRuleMatchesWithCaptureGroups_AppliesReplacement; test:NodeTranslationOptionsValidatorTests.Validate_AreaPathMapping_LookbehindPatternRejectedByRuntimeOptions_Fails; test:NodeTranslationToolTests.IsEnabled_ReturnsFalse_WhenToolConfiguredAsDisabled
- Source: specs/023 FR-002..FR-004b, FR-023
- See: R-MOD-502

### B-MOD-514: Unmatched paths swap the project name; foreign paths are marked external
A path with no matching rule that starts with the source project has the project swapped for the target project, and a path from another project is marked external.
- Why: the common case needs no rules, and foreign paths must not be created silently.
- Applies to: NodeTranslation tool
- Checked by: test:NodeTranslationToolTests.TranslatePath_WhenNoRuleMatches_AutoSwapsProjectName; test:NodeTranslationToolTests.TranslatePath_WhenPathFromOtherProject_MarksAsExternal
- Source: specs/023 FR-005, FR-025
- See: B-MOD-516

### B-MOD-515: Node creators build missing ancestors root to leaf
Ensuring a path creates every missing ancestor in order and does not create empty leaf nodes from trailing separators.
- Why: target APIs reject children of missing parents.
- Applies to: AzureDevOps, TFS and Simulated node creators
- Checked by: test:AzureDevOpsNodeCreatorTests.EnsureExistsAsync_AreaPath_CreatesMissingHierarchyWithClassificationNodesApi; test:AzureDevOpsNodeCreatorTests.EnsureExistsAsync_PathWithTrailingSeparator_DoesNotCreateEmptyLeafNode; test:TfsNodeCreatorTests.EnsureExistsAsync_AreaPath_CreatesMissingHierarchy; test:SimulatedNodeCreatorTests.EnsureExistsAsync_AreaPath_AddsHierarchyToInMemoryStructure
- Source: specs/023 FR-006..FR-008; specs/029 FR-026
- See: B-MOD-518

### B-MOD-516: External paths are skipped when the skip option is on
With the skip option enabled, a revision whose area path is external is skipped before field replay and no node is created for it.
- Why: operators choose to drop unresolvable history rather than fail.
- Applies to: WorkItems import, node readiness
- Checked by: test:WorkItemResolutionProcessorTests.ProcessAsync_WhenAreaPathIsExternalAndSkipEnabled_SkipsRevisionBeforeFieldReplay; test:NodeReadinessOrchestratorTests.ExecuteAsync_ReferencedPaths_WithExternalAreaAndSkipEnabled_SkipsNodeCreation
- Source: specs/023 FR-009, FR-011
- See: B-MOD-514

### B-MOD-517: Language override normalises the root segment before mapping
A configured area or iteration language override replaces only the localised root segment, before rules are applied.
- Why: localised servers name the root differently from the target.
- Applies to: NodeTranslation tool
- Checked by: test:NodeTranslationToolTests.TranslatePath_AreaLanguageOverride_NormalisesLocalisedRootThenAutoSwaps; test:NodeTranslationToolTests.TranslatePath_IterationLanguageOverride_NormalisesLocalisedRootThenAutoSwaps
- Source: specs/023 FR-012..FR-014; specs/024 FR-N10
- See: B-MOD-513

### B-MOD-518: Node import replicates or ensures paths and resumes without duplicates
Node import replicates the source tree and/or ensures referenced paths, sets iteration dates, records each created node, and skips recorded nodes on the next run.
- Why: Everything resumes; re-runs must not duplicate nodes.
- Applies to: NodesModule, node readiness
- Checked by: test:NodesModuleTests.ImportAsync_CallsReplicateSourceTree_WhenOptionEnabled; test:NodesModuleTests.ImportAsync_DoesNotCallEnsurer_WhenReplicateSourceTreeDisabled; test:NodeEnsurerTests.ReplicateSourceTreeAsync_ResumesAndSkipsAlreadyReplicatedNodes; test:NodeEnsurerTests.ReplicateSourceTreeAsync_SetsIterationDatesWhenProvided; test:NodeReadinessOrchestratorTests.ExecuteAsync_CreatedNodePaths_ArePersistedAndSkippedOnNextRun
- Source: specs/023 FR-015..FR-016a, FR-026; specs/024 FR-N04, FR-N06; specs/029 FR-001..FR-003; specs/038 FR-007
- See: B-MOD-515

### B-MOD-519: Export captures the source classification tree
Node export writes the full area and iteration tree to the package.
- Why: import and prepare read the tree from files, not from the source.
- Applies to: NodesModule export
- Checked by: test:ClassificationTreeCaptureTests.CaptureAsync_WritesArtifactWithAreaAndIterationNodes; test:NodesModuleTests.ExportAsync_DelegatesToCapture_WhenEnabled
- Source: specs/023 FR-015a, FR-028; specs/024 FR-N03
- See: B-MOD-518

### B-MOD-520: Node translation validation lists every external path
Validation reports each referenced path that no rule or project swap can anchor.
- Why: configuration gaps surface before import.
- Applies to: NodeTranslation validator
- Checked by: test:NodeTranslationValidatorTests.ValidateAsync_ExternalPath_ReportsUnanchored; test:NodeTranslationValidatorTests.ValidateAsync_MultipleExternalPaths_AllReported
- Source: specs/023 FR-021
- See: B-MOD-533

### B-MOD-521: Node readiness runs, translated, before revision replay
WorkItems import makes required nodes ready, using translated paths, before replaying the first revision.
- Why: revisions fail if their area or iteration does not exist.
- Applies to: WorkItems import
- Checked by: test:WorkItemsModuleImportTests.ImportAsync_DispatchesNodeReadinessBeforeRevisionReplay; test:WorkItemsModuleImportTests.ImportAsync_WithReplicateSourceTreeEnabled_ReplicatesSourceTreeBeforeRevisionReplay; test:NodeReadinessOrchestratorTests.ExecuteAsync_ReferencedPaths_TranslatesBeforeCreatingNodes
- Source: specs/023 FR-024; specs/024 FR-N05; specs/035 FR-006, FR-007
- See: B-MOD-518

### B-MOD-522: Identity export writes one descriptor per line
Identities export writes each source identity as one JSON line in the descriptors artefact.
- Why: streaming-friendly input for prepare and import.
- Applies to: IdentitiesModule export
- Checked by: test:IdentitiesModuleTests.ExportAsync_WritesDescriptorsJsonl_WhenIdentitiesExist
- Source: specs/024 FR-I03
- See: B-MOD-523

### B-MOD-523: Identity translation prefers explicit override, then prepared match, then default
Translation returns the operator override if present, otherwise the prepared match, otherwise the configured default, otherwise the source value; lookups are case-insensitive.
- Why: operators must be able to override automatic matching.
- Applies to: identity translation tool
- Checked by: test:IdentityTranslationToolPurityTests.Translate_ExplicitOverride_WinsOverPreparedAndDefault; test:IdentityTranslationToolPurityTests.Translate_PreparedMatch_UsedWhenNoOverride; test:IdentityTranslationToolPurityTests.Translate_Unresolved_FallsBackToConfiguredDefault; test:IdentityTranslationToolPurityTests.Translate_Unresolved_NoDefault_PassesSourceThrough; test:IdentityTranslationToolPurityTests.Translate_LookupsAreCaseInsensitive
- Source: specs/024 FR-I04, FR-I05
- See: B-MOD-545

### B-MOD-524: Module validation rejects missing or malformed artefacts
Identities, Nodes and Teams validation add an error when their artefact is missing, malformed or lacks required fields.
- Why: import must not start on a broken package.
- Applies to: IdentitiesModule, NodesModule, TeamsModule
- Checked by: test:IdentitiesModuleTests.ValidateAsync_AddsError_WhenDescriptorsFileMissing; test:IdentitiesModuleTests.ValidateAsync_AddsError_WhenDescriptorFieldMissing; test:NodesModuleTests.ValidateAsync_AddsError_WhenSourceTreeJsonMissing; test:TeamsModuleTests.ValidateAsync_AddsError_WhenTeamJsonIsMalformed
- Source: specs/024 FR-I07, FR-N07, FR-013; specs/029 FR-004
- See: B-MOD-531

### B-MOD-525: Team extensions are independently switchable
Each Teams extension can be disabled on its own, and all are enabled by default.
- Why: operators choose which team aspects to migrate.
- Applies to: TeamsModule
- Checked by: test:ModuleOptionsConfigurationTests.TeamsModuleOptions_CanDisableIndividualExtensions; test:ModuleOptionsConfigurationTests.TeamsModuleOptions_ExtensionDefaults_AreAllEnabled
- Source: specs/024 FR-004
- See: B-MOD-551

### B-MOD-526: Team paths go through node translation, or pass through when it is off
Team area and iteration paths are translated by the node translation tool when its extension is on, and used unchanged when no tool is configured.
- Why: team settings must point at the same nodes work items use.
- Applies to: TeamsModule import
- Checked by: test:TeamsModuleTests.ImportAsync_TranslatesIterationPaths_ViaNodeTranslationTool; test:TeamsModuleTests.ImportAsync_TranslatesDefaultAndIncludedAreaPaths_ViaNodeTranslationTool; test:TeamsModuleTests.ImportAsync_AssignsIterations_WithPathPassThrough_WhenNoTranslationTool
- Source: specs/024 FR-005, FR-017
- See: B-MOD-546

### B-MOD-527: Team settings export is byte-stable
Team settings returned by the source are written to the package byte for byte.
- Why: deterministic packages.
- Applies to: TeamsModule export
- Checked by: test:TeamExtensionParityTests.TeamsCorePipeline_WhenSettingsReturned_WritesSettingsJsonByteForByte
- Source: specs/024 FR-006
- See: B-MOD-530

### B-MOD-528: Team members are added through identity mapping
Members are added under their mapped target identity, and a member that resolves only to the default identity is skipped.
- Why: unmapped people must not all collapse onto one default account.
- Applies to: TeamsModule import
- Checked by: test:TeamsModuleTests.ImportAsync_AddsMembersWithIdentityMapping; test:TeamsModuleTests.ImportTeam_SkipsMember_WhenIdentityResolvesToDefault_GAP006; test:TeamsModuleTests.ImportTeam_AddsMember_WhenIdentityResolvesToNonDefault_GAP006
- Source: specs/024 FR-007; specs/038 FR-010
- See: B-MOD-523

### B-MOD-529: Team capacity is exported and set per iteration
Capacity is written to its own artefact on export and set for each iteration on import, and skipped when the extension is disabled.
- Why: sprint capacity is part of team state.
- Applies to: TeamsModule capacity extension
- Checked by: test:TeamExportCapacityTests.CapacityExtension_WhenCapacityEnabled_WritesCapacityToSeparateArtifact; test:TeamsModuleTests.ImportAsync_SetsCapacity_ForEachIteration; test:TeamsModuleTests.ImportAsync_SkipsCapacity_WhenCapacityExtensionDisabled
- Source: specs/024 FR-008
- See: B-MOD-525

### B-MOD-530: Teams export writes one file per team, filtered by scope
Teams export writes one team file per team in scope, where scope is all teams or a case-insensitive name filter.
- Why: per-team files keep export resumable and diffable.
- Applies to: TeamsModule export
- Checked by: test:TeamsModuleTests.ExportAsync_WritesTeamJson_PerTeam; test:TeamsModuleTests.ExportAsync_AppliesFilter_WhenScopeIsTeams; test:ModuleOptionsConfigurationTests.TeamsModuleOptions_DefaultScope_IsAll
- Source: specs/024 FR-009 (corrected: written via IPackageAccess, not IArtefactStore), FR-011
- See: B-MOD-527

### B-MOD-531: Prepare writes a readiness report per module
Prepare writes a report of resolved items and findings for WorkItems, Nodes and Teams.
- Why: operators review blockers before any target write.
- Applies to: WorkItems, Nodes, Teams prepare
- Checked by: test:WorkItemsModulePrepareTests.PrepareAsync_WritesResolvedReport_WhenRevisionArtefactsArePresent; test:NodesPrepareValidationTests.PrepareAsync_ValidSourceTree_ReportsResolvedNodesAndNoFindings; test:TeamsPrepareValidationTests.PrepareAsync_ValidTeamArtefacts_ReportsResolvedTeamsAndNoFindings
- Source: specs/029 FR-P01, FR-P09; specs/035 FR-001, FR-002
- See: B-MOD-533

### B-MOD-532: Work item type checks use the mapped target type
Prepare checks work item types against the target after applying configured type mapping.
- Why: a mapped type must not be reported as missing.
- Applies to: WorkItems prepare
- Checked by: test:WorkItemTypeValidatorTests.EvaluateAsync_UsesMappedTargetType_WhenFieldTransformMapValueConfigured
- Source: specs/029 FR-P04, FR-032; specs/035 FR-004
- See: B-MOD-531

### B-MOD-533: Missing target node paths block prepare
Prepare reports a blocking finding for each distinct referenced path missing on the target.
- Why: import would otherwise fail mid-run.
- Applies to: WorkItems/Nodes prepare
- Checked by: test:NodePathValidatorTests.EvaluateAsync_ReturnsBlockingFindings_WhenDistinctPathsAreMissingOnTarget; test:NodesPrepareValidationTests.PrepareAsync_MissingSourceTree_ReportsBlockingMissingArtefactFinding
- Source: specs/029 FR-P02, FR-P03, FR-P06; specs/035 FR-003
- See: B-MOD-531

### B-MOD-534: Revisions replay in lexicographic folder order from one enumeration
Import enumerates revision folders once, in lexicographic order, and processes them one at a time.
- Why: Stream, never materialize; deterministic order.
- Applies to: WorkItems import
- Checked by: test:StreamingImportReplayTests.ImportAsync_ProcessesEachRevision_InLexicographicFolderOrder; test:StreamingImportReplayTests.ImportAsync_EnumeratesOnceSteaming_WhenManyRevisionFolders
- Source: specs/029 FR-006, FR-007; specs/035 FR-009
- See: B-MOD-535

### B-MOD-535: Revision import resumes at the next incomplete stage
Each revision runs through ordered stages, the cursor records the last completed stage, and resume starts at the next stage.
- Why: Everything resumes without repeating writes.
- Applies to: WorkItems import
- Checked by: test:WorkItemResolutionProcessorTests.ProcessAsync_WhenResumingFromAppliedLinks_SkipsCreatedOrUpdatedAndAppliedFields; test:ImportResumeDecisionResolverTests.Resolve_ExactFolder_StageAppliedLinks_ResumesAtUploadedAttachments; test:ImportWorkItemStateStoreTests.ResolveResumeDecision_WhenCursorIsUploadedAttachments_ResumesAtAppliedComments
- Source: specs/029 FR-008, FR-013; specs/035 FR-011
- See: B-MOD-534

### B-MOD-536: Mapped work items are updated, unmapped ones created
A revision for a source item with a stored mapping updates that target item; otherwise a new target item is created.
- Why: no duplicate target work items.
- Applies to: WorkItems import
- Checked by: test:WorkItemResolutionProcessorTests.ProcessAsync_WhenWorkItemAlreadyMapped_DoesNotCreateDuplicate; test:WorkItemResolutionProcessorTests.ProcessAsync_WhenWorkItemNotMapped_CreatesNewWorkItem
- Source: specs/029 FR-009; specs/035 FR-010; specs/037 FR-001, FR-006
- See: B-MOD-544

### B-MOD-537: Identity fields are resolved once per revision before write
Identity field values are resolved through identity mapping before the revision is written, once per distinct value.
- Why: correct people on the target with minimal lookups.
- Applies to: WorkItems import
- Checked by: test:WorkItemResolutionProcessorTests.ProcessAsync_WhenIdentityFieldPresent_ResolvesViaIdentityMappingService; test:WorkItemResolutionProcessorTests.ProcessAsync_WhenIdentityValueAppearsInMultipleFields_ResolvesOnlyOncePerRevision
- Source: specs/029 FR-010; specs/035 FR-012
- See: B-MOD-523

### B-MOD-538: Attachments upload once and record their target id
An unmapped attachment is uploaded and its target id stored before the next one, and an attachment missing from the package is skipped.
- Why: resume must not re-upload attachments.
- Applies to: attachment replay
- Checked by: test:AttachmentReplayServiceTests.ReplayAsync_UploadsUnmappedAttachment_AndPersistsMapping; test:AttachmentReplayServiceTests.ReplayAsync_WhenAttachmentBinaryNotInEnumeratedSet_SkipsUpload; test:ImportWorkItemStateStoreTests.SetAttachmentMappingAsync_ThenGetAttachmentMappingAsync_RoundTripsValue
- Source: specs/029 FR-015, FR-017, FR-018
- See: B-MOD-535

### B-MOD-539: Embedded images are captured on export and rewritten on import
Export downloads embedded images once per URL and rewrites references to package files; import uploads them and rewrites references to target URLs.
- Why: images must not point back at the source system.
- Applies to: embedded image export and replay
- Checked by: test:EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_WhenAdoImageUrl_DownloadsAndRewritesSrc; test:EmbeddedImageExportServiceTests.ExportImagesFromHtmlAsync_WhenSameUrlTwice_DownloadsOnce; test:ImportEmbeddedImagesTests.ProcessAsync_UploadsImageAndRewritesUrl_WhenEmbeddedImagesExtensionEnabled
- Source: specs/029 FR-019, FR-028, FR-029; specs/035 FR-020
- See: B-MOD-540

### B-MOD-540: Replay levers switch attachments, images and transforms off cleanly
Disabled attachment or image replay is skipped and leaves original URLs, and field transforms cannot be on while revision replay is off.
- Why: operators run partial replays deterministically.
- Applies to: WorkItems import options
- Checked by: test:WorkItemsModuleImportTests.ImportAsync_WhenReplayLeversDisableAttachmentsAndImages_PassesDisabledExtensionsToProcessor; test:ImportEmbeddedImagesTests.ProcessAsync_SkipsUploadAndPreservesOriginalUrl_WhenEmbeddedImagesExtensionDisabled; test:WorkItemOptionsValidatorTests.Validate_RevisionReplayDisabledAndFieldTransformEnabled_Fails
- Source: specs/029 FR-020; specs/035 FR-015..FR-021
- See: B-MOD-539

### B-MOD-541: Unresolved identities warn in prepare without blocking
Prepare reports unresolved identities as warnings and completes.
- Why: unmatched people should not stop a migration by default.
- Applies to: WorkItems prepare
- Checked by: test:IdentityMappingValidatorTests.EvaluateAsync_ReturnsWarningFindings_WhenIdentityMappingServiceLeavesEntriesUnresolved; test:PrepareFeaturesDslTests.Prepare_UnresolvedIdentities_CompletesWithWarningTelemetry_ForSimulated; test:PrepareFeaturesDslTests.Prepare_UnresolvedIdentities_CompletesWithWarningTelemetry_ForAzureDevOpsServices
- Source: specs/029 FR-P07; specs/035 FR-005
- See: B-MOD-531

### B-MOD-542: Missing attachment or image binaries block prepare
Prepare reports blocking findings when attachment or embedded image binaries referenced by revisions are absent.
- Why: import would otherwise lose content silently.
- Applies to: WorkItems prepare
- Checked by: test:WorkItemsModulePrepareTests.PrepareAsync_WritesBlockingFindings_WhenAttachmentAndImageBinariesAreMissing
- Source: specs/035 FR-005b, FR-005c
- See: B-MOD-531

### B-MOD-543: Import calls only the target
Work item import reads the package and calls only the target API.
- Why: Source -> Files -> Target.
- Applies to: WorkItems import
- Checked by: test:StreamingImportReplayTests.ImportAsync_CallsOnlyTargetApi_NeverSourceApi
- Source: specs/035 FR-025
- See: Constitution 1

### B-MOD-544: Resolution strategies seed mappings and record provenance
A seeding strategy that finds an existing target item stores the mapping and skips creation, and every new creation records provenance.
- Why: re-imports onto pre-populated targets do not duplicate items.
- Applies to: work item resolution
- Checked by: test:WorkItemResolutionStrategiesTests.ImportAsync_CallsSeedAsync_AndSkipsCreation_WhenTargetFieldStrategySeededMapping; test:WorkItemResolutionStrategiesTests.ImportAsync_CallsSeedAsync_AndSkipsCreation_WhenTargetHyperlinkStrategySeededMapping; test:WorkItemResolutionStrategiesTests.ImportAsync_WritesProvenance_AfterNewWorkItemCreated
- Source: specs/037 FR-005, FR-007
- See: B-MOD-536

### B-MOD-545: Prepare matches identities by UPN, then unique display name
Identity prepare matches by case-insensitive UPN, then by normalised display name, and leaves ambiguous matches unresolved.
- Why: an ambiguous match is worse than none.
- Applies to: identities prepare
- Checked by: test:IdentitiesOrchestratorPrepareTests.PrepareAsync_UpnMatch_CachesResolvedTarget; test:IdentitiesOrchestratorPrepareTests.PrepareAsync_DisplayNameMatch_WhenNoUpn_CachesResolvedTarget; test:IdentitiesOrchestratorPrepareTests.PrepareAsync_AmbiguousDisplayName_LeavesUnresolved; test:DisplayNameIdentityMatchingStrategyTests.Match_WhitespaceAndUnicodeNfc_AreNormalised
- Source: specs/038 FR-001..FR-003
- See: B-MOD-523

### B-MOD-546: Untranslatable team paths are skipped with a warning
A team iteration or area path that cannot be translated is skipped and the team import continues.
- Why: one bad path must not stop a team.
- Applies to: TeamsModule import
- Checked by: test:TeamsModuleTests.ImportAsync_SkipsIteration_WhenPathUntranslatable_GAP005; test:TeamsModuleTests.ImportTeamAreaPaths_SkipsIncludedPath_WhenUntranslatable; test:TeamsModuleTests.ImportTeamAreaPaths_DoesNotCallSetAreaPaths_WhenDefaultPathUntranslatable
- Source: specs/038 FR-009, FR-011
- See: B-MOD-526

### B-MOD-547: Board configuration export captures five board aspects
Board export writes columns (with WIP limits and state mappings), swimlanes, card rules, backlog metadata and taskboard columns, without backlog visibility flags.
- Why: team boards are part of team state.
- Applies to: Teams board configuration extension
- Checked by: test:BoardConfigTeamExtensionTests.Export_WhenBoardColumnsEnabled_WritesBoardConfigJson; test:BoardConfigTeamExtensionTests.Export_WhenSwimLanesExist_WritesBoardConfigWithSwimLanes; test:BoardConfigTeamExtensionTests.Export_WhenCardRulesExist_WritesCardRulesToBoardConfig; test:BoardConfigTeamExtensionTests.Export_WhenBacklogsExist_WritesBacklogMetadata; test:BoardConfigTeamExtensionTests.Export_WhenTaskboardColumnsExist_WritesTaskboardColumns; test:BoardConfigTeamExtensionTests.Export_DoesNotWriteBacklogVisibilityFlags
- Source: specs/039 FR-001..FR-005
- See: B-MOD-548

### B-MOD-548: Board configuration import applies each aspect per board
Import updates columns, swimlanes, card rules and taskboard columns on each matching target board.
- Why: restores the exported board layout.
- Applies to: Teams board configuration extension
- Checked by: test:BoardConfigTeamExtensionTests.Import_WhenReplaceMode_UpdatesBoardColumnsPerBoard; test:BoardConfigTeamExtensionTests.Import_WhenReplaceMode_UpdatesSwimLanesPerBoard; test:BoardConfigTeamExtensionTests.Import_WhenReplaceMode_UpdatesCardRulesPerBoard; test:BoardConfigTeamExtensionTests.Import_WhenReplaceMode_UpdatesTaskboardColumns
- Source: specs/039 FR-007..FR-011
- See: B-MOD-552

### B-MOD-549: Missing target boards or teams are skipped with a warning
A board absent on the target, or a team with no target id, is skipped with a warning and other boards continue.
- Why: partial targets must not abort the import.
- Applies to: Teams board configuration extension
- Checked by: test:BoardConfigTeamExtensionTests.Import_WhenBoardAbsentFromTarget_LogsWarningAndContinuesOtherBoards; test:BoardConfigTeamExtensionTests.Import_WhenTargetEntityIdNull_ReturnsEarlyWithoutUpdates
- Source: specs/039 FR-012, FR-017
- See: B-MOD-550

### B-MOD-550: State mappings to absent target states are dropped and reported
A column state mapping that names a state the target process lacks is omitted, reported, and import continues.
- Why: zero silent failures on process differences.
- Applies to: Teams board configuration extension, board merge tool
- Checked by: test:BoardConfigTeamExtensionTests.Import_WhenStateMappingReferencesAbsentTargetState_OmitsMappingAndContinues; test:BoardConfigMergeToolTests.FilterInvalidStateMappings_OmitsUnknownStates_AndReportsThem
- Source: specs/039 FR-013
- See: B-MOD-549

### B-MOD-551: Each board aspect can be switched off
Each board configuration aspect is skipped on export and import when its switch is off.
- Why: operators choose which board aspects to carry.
- Applies to: Teams board configuration extension
- Checked by: test:BoardConfigTeamExtensionTests.Export_WhenCardRulesDisabled_OmitsCardRules; test:BoardConfigTeamExtensionTests.Import_WhenColumnsDisabled_SkipsColumnUpdates; test:BoardConfigTeamExtensionTests.Export_WhenTaskboardColumnsDisabled_OmitsTaskboard
- Source: specs/039 FR-014
- See: B-MOD-525

### B-MOD-552: Board import mode is replace, merge or skip, and replace is idempotent
Replace applies the package, merge keeps target-only items, skip leaves configured targets alone (and applies to unconfigured ones), and a repeated replace yields identical state.
- Why: one setting governs overwrite behaviour, and re-runs are safe.
- Applies to: Teams board configuration extension
- Checked by: test:BoardConfigTeamExtensionTests.Import_WhenMergeMode_PreservesTargetOnlyColumns; test:BoardConfigTeamExtensionTests.Import_WhenSkipModeAndTargetHasConfig_SkipsAllUpdates; test:BoardConfigTeamExtensionTests.Import_WhenSkipModeAndTargetHasNoConfig_AppliesPackageAsReplace; test:BoardConfigTeamExtensionTests.Import_WhenReplaceModeRunTwice_ProducesIdenticalTargetState
- Source: specs/039 FR-016, SC-004
- See: B-MOD-548

### docs/specs/agent/behaviour.md

### B-AGT-501: Tools bind options from the active job's package config
Tool options bind from the configuration of the job being run, and the accessor exposes only the active job's config.
- Why: one agent runs many jobs; config must not leak between them.
- Applies to: JobAgentWorker, TfsJobAgentWorker, tools
- Checked by: test:ToolOptionsConfigurationTests.FieldTransformToolServices_BindOptions_FromCurrentPackageConfigAccessor; test:CurrentRuntimeContextAccessorsTests.CurrentPackageConfigAccessor_SetThenClear_ExposesOnlyActiveConfiguration; test:FieldTransformToolLifetimeTests.FieldTransformTool_FollowsCurrentPackageConfig_AcrossJobs; test:JobAgentWorkerDispatchTests.OnJobAsync_WhenMigrationExecutionThrows_ClearsCurrentPackageConfigAccessor; test:TfsJobAgentWorkerTests.PackageMigrationConfigLoader_LoadAsync_EmitsConfigReadSpan_Net481
- Source: specs/025 FR-002, FR-003, FR-013
- See: B-AGT-502

### B-AGT-502: A job without config fails before any module runs
When the job's migration config is absent, the agent signals a failed terminal state and runs no module.
- Why: running on defaults would migrate the wrong thing.
- Applies to: JobAgentWorker
- Checked by: test:JobAgentWorkerDispatchTests.OnJobAsync_WhenConfigAbsent_SignalsFailTerminal; test:JobAgentWorkerDispatchTests.OnJobAsync_WhenConfigAbsent_DoesNotExecuteModules
- Source: specs/025 FR-005
- See: B-AGT-501

### B-AGT-503: The task list is pushed before the job reports ready
The agent builds the execution plan and pushes the task list before emitting job-ready.
- Why: observers see the full plan before progress starts.
- Applies to: JobAgentWorker
- Checked by: test:JobAgentWorkerDispatchTests.OnJobAsync_Dependencies_EmitsJobReadyAfterPushingTaskList
- Source: specs/028.1 FR-001..FR-003
- See: B-AGT-504

### B-AGT-504: Plan tasks carry module dependencies
Import tasks depend on the tasks of the modules they declare (WorkItems on Identities and Nodes), and dependencies on disabled or unknown modules are omitted.
- Why: order follows data dependencies, not operator ordering.
- Applies to: JobExecutionPlanBuilder
- Checked by: test:JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_ImportPhase_WorkItemsDependsOnIdentitiesAndNodes; test:JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_DependencyOnDisabledModule_DependencyOmittedFromTask; test:JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_DependencyOnNonExistentModule_LogsWarningAndOmitsDependency
- Source: specs/028.2 FR-001, FR-002; specs/029 FR-021
- See: B-AGT-507

### B-AGT-505: A circular task dependency fails plan building
Plan building throws when task dependencies form a cycle.
- Why: a cycle would deadlock execution.
- Applies to: JobExecutionPlanBuilder
- Checked by: test:JobExecutionPlanBuilderDependsOnTests.BuildPlanAsync_CircularDependency_ThrowsInvalidOperationException
- Source: specs/028.2 FR-003
- See: B-AGT-504

### B-AGT-506: Independent tasks run concurrently
Tasks whose dependencies are met run concurrently.
- Why: throughput without breaking order.
- Applies to: JobPlanOrchestrator
- Checked by: test:JobPlanOrchestratorTests.ExportAsync_AllModulesEnabled_RunsConcurrently; test:JobPlanOrchestratorTests.ImportAsync_WorkItemsDependsOnIdentities_WaitsForIdentities
- Source: specs/028.2 FR-006
- See: B-AGT-510

### B-AGT-507: A failed or skipped dependency skips its dependants
A task whose dependency failed or was skipped is marked skipped without running its handler.
- Why: no import on top of missing prerequisites.
- Applies to: JobPlanOrchestrator
- Checked by: test:JobPlanOrchestratorTests.ImportAsync_IdentitiesFails_WorkItemsSkipped; test:JobPlanOrchestratorTests.DispatchTasksAsync_SkippedDependency_SkipsDependentTaskWithoutInvokingHandler; test:JobPlanOrchestratorTests.ImportAsync_DisabledDependency_DependentSkipped
- Source: specs/028.2 FR-007; specs/029 FR-022
- See: B-AGT-504

### B-AGT-508: The plan is persisted in the package and resumes
The plan is saved through the package boundary after each status change; on load, running tasks reset to pending and only pending tasks run.
- Why: Everything resumes.
- Applies to: JobPlanOrchestrator, JobExecutionPlanBuilder
- Checked by: test:JobPlanOrchestratorTests.DispatchTasksAsync_WithPackageBoundary_PersistsPlanViaPackageMeta; test:JobPlanOrchestratorTests.LoadOrResetAsync_RunningTasksAreResetToPending; test:JobPlanOrchestratorTests.ExportAsync_PartialResume_OnlyPendingTaskExecuted; test:JobExecutionPlanBuilderTests.BuildAndSaveAsync_PartiallyCompletedPlan_ReturnsExistingPlanWithMixedStatuses
- Source: specs/028.2 FR-008, FR-009
- See: B-AGT-509

### B-AGT-509: ForceFresh discards the saved plan
ForceFresh deletes the stored plan and rebuilds it with every task pending.
- Why: operators can restart cleanly.
- Applies to: JobPlanOrchestrator
- Checked by: test:JobPlanOrchestratorTests.ExportAsync_ForceFresh_DeletesPlanAndRebuildsWithAllTasksPending_AllModulesCalled
- Source: specs/028.2 FR-010
- See: B-AGT-508

### B-AGT-510: A failing task does not cancel its siblings
Sibling tasks run to completion when one fails; only its dependants are affected.
- Why: maximise completed work per run.
- Applies to: JobPlanOrchestrator
- Checked by: test:JobPlanOrchestratorTests.ImportAsync_FailedTaskDoesNotCancelSiblings
- Source: specs/028.2 FR-012
- See: B-AGT-507

### B-AGT-511: Import runs prepare first
An import job runs the prepare phase before the import phase.
- Why: blockers are found before target writes.
- Applies to: JobAgentWorker
- Checked by: test:JobAgentWorkerDispatchTests.OnJobAsync_Import_RunsPrepareBeforeImportPhaseExecution
- Source: specs/029 FR-023
- See: B-MOD-531

### B-AGT-512: Dependency analysis consumes per-project captures
Dependency capture writes a per-project file and the dependency analyser combines them into the analysis CSV and diagram, failing if a capture is missing.
- Why: analysis reads files, not live systems.
- Applies to: DependencyCapture, DependencyAnalyser
- Checked by: test:DependencyAnalyserTests.DependencyCapture_WritesPerProjectCsvThatDependencyAnalyserConsumes; test:DependencyAnalyserTests.AnalyseAsync_WritesAnalysisDependenciesCsvAndMmd; test:DependencyAnalyserTests.AnalyseAsync_EC5_WhenPerProjectCsvAbsent_ThrowsAndDoesNotWriteConsolidatedOutput
- Source: specs/030 FR-009, FR-010, FR-013; specs/032 FR-007
- See: R-AGT-502

### B-AGT-513: Analysers warn on empty output
An analyser that produces no rows or finds zero totals logs a warning.
- Why: silent zero output hides failures.
- Applies to: DependencyAnalyser, InventoryAnalyser
- Checked by: test:DependencyAnalyserTests.AnalyseAsync_LogsWarningWhenNoDependencyRows; test:InventoryAnalyserTests.AnalyseAsync_LogsWarningsForMissingModuleFilesAndZeroTotals
- Source: specs/030 FR-018
- See: B-AGT-512

### B-AGT-514: Analyser context resolves endpoint-pair, then organisations, then base
The plan builder gives an analyser the most specific context it implements.
- Why: each analyser gets exactly the scope it declares.
- Applies to: JobExecutionPlanBuilder
- Checked by: test:JobExecutionPlanBuilderContextResolutionTests.ResolveAnalyseContextForAnalyser_WhenBothInterfacesImplemented_PrefersEndpointPair; test:JobExecutionPlanBuilderContextResolutionTests.ResolveAnalyseContextForAnalyser_WhenOrganisationsAnalyser_ReturnsOrganisationsContext; test:JobExecutionPlanBuilderContextResolutionTests.ResolveAnalyseContextForAnalyser_WhenBaseAnalyser_ReturnsBaseContext
- Source: specs/030 FR-026
- See: B-AGT-512

### B-AGT-515: Inventory analysis consolidates module inventories
The inventory analyser writes root inventory artefacts from the per-module inventories.
- Why: one inventory view per package.
- Applies to: InventoryAnalyser
- Checked by: test:InventoryAnalyserTests.AnalyseAsync_WritesRootInventoryArtefactsWithContent
- Source: specs/030 FR-027
- See: B-AGT-513

### B-AGT-516: Capture tasks dispatch to the handler named in the task id
A capture task runs the capture handler whose name matches its id, and fails when none matches.
- Why: one dispatch path for all capture participants.
- Applies to: JobPlanOrchestrator
- Checked by: test:JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_WorkitemsId_RoutesToWorkitemsHandler; test:JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_DependenciesId_RoutesToDependenciesHandler; test:JobPlanOrchestratorTests.DispatchTasksAsync_CaptureTask_NoMatchingHandler_LogsErrorAndFailsTask
- Source: specs/032 FR-005, FR-006, FR-015
- See: B-AGT-512

### docs/specs/package/behaviour.md

### B-PKG-501: Project-scoped state wins over root state
Cursor reads prefer project-scoped state over package-root state.
- Why: the most specific scope is authoritative.
- Applies to: checkpointing
- Checked by: test:LegacyCheckpointPrecedenceTests.ReadCursorAsync_ProjectScopedPrecedesLegacyRoot; test:CheckpointingServiceTests.ReadCursorAsync_WhenActionQualified_UsesProjectScopedKey
- Source: specs/033 FR-003, FR-014 (org-level precedence unproven)
- See: B-PKG-503

### B-PKG-502: Run folders are recognised as audit-only
Paths under the run folder are identified as run-scoped and excluded from resume decisions.
- Why: multiple runs must not change resume outcomes.
- Applies to: run scope guard
- Checked by: test:RunScopeAuthorityGuardTests.IsRunScopedPath_WhenRunFolderPath_ReturnsTrue; test:RunAuditFolderResilienceTests.IsRunScopedPath_WithMissingOrMalformedPath_DoesNotThrow
- Source: specs/033 FR-004, FR-011
- See: architecture-boundaries.md rule 12

### B-PKG-503: Cursors are keyed by action and module
Cursor identities include action and module, so inventory, export and import never share a cursor.
- Why: no cross-action resume collisions.
- Applies to: checkpointing
- Checked by: test:MultiRunAuthorityIsolationTests.ActionQualifiedCursors_DoNotCollideAcrossExportAndImport; test:ActionQualifiedCursorIdentityTests.Build_WithDifferentActions_ProducesDifferentKeys; test:InventoryCompatibilitySemanticsTests.InventoryCursorIdentity_UsesActionQualifiedNamespace
- Source: specs/033 FR-005..FR-007
- See: B-PKG-501

### B-PKG-504: Resume state persists at batch or interval thresholds
Progress state is persisted when a batch threshold or the maximum interval is reached.
- Why: resumed runs restart near the latest checkpoint.
- Applies to: runtime state progress
- Checked by: test:RuntimeStateProgressTests.ShouldPersist_WhenProcessedSincePersist_ReachesBatchThreshold; test:RuntimeStateProgressTests.ShouldPersist_WhenMaximumIntervalElapsed; test:RuntimeStateProgressTests.ShouldNotPersist_WhenBatchAndIntervalThresholdsNotMet
- Source: specs/033 FR-009, FR-013
- See: B-PKG-503

### B-PKG-505: Package enumeration is lexicographic
Enumerating package content yields entries in lexicographic order.
- Why: deterministic streaming without in-memory sort.
- Applies to: IPackageAccess
- Checked by: test:PackageBoundaryTests.EnumerateAsync_YieldsLexicographicStoreEntries
- Source: specs/034 FR-003
- See: B-MOD-534

### B-PKG-506: Package operations fail fast with stable error codes
A package operation without an active store or required run id throws a package exception with a stable code.
- Why: missing context must not write to a wrong location.
- Applies to: IPackageAccess
- Checked by: test:PackageBoundaryErrorContractTests.RequestAsync_NoActiveStore_ThrowsPackageOperationExceptionWithStableCode; test:PackageBoundaryErrorContractTests.AppendLogAsync_MissingRunId_ThrowsPackageValidationExceptionWithStableCode
- Source: specs/034 FR-005
- See: B-PKG-510

### B-PKG-507: Package boundary behaves the same for every connector
Cursor reads through the package boundary give equivalent results for Simulated, Azure DevOps Services and TFS.
- Why: connector parity.
- Applies to: IPackageAccess
- Checked by: test:PackageBoundaryConnectorParityTests.ReadCursorAsync_UsesEquivalentPackageBoundarySemantics_ForSimulated; test:PackageBoundaryConnectorParityTests.ReadCursorAsync_UsesEquivalentPackageBoundarySemantics_ForAzureDevOpsServices; test:PackageBoundaryConnectorParityTests.ReadCursorAsync_UsesEquivalentPackageBoundarySemantics_ForTeamFoundationServer
- Source: specs/034 FR-007
- See: Constitution 10

### B-PKG-508: Run logs append to the run stream
Log appends through the package boundary go to the current run's stream.
- Why: run logs stay separate from authoritative state.
- Applies to: IPackageAccess
- Checked by: test:PackageBoundaryTests.AppendLogAsync_AppendsToRunStream
- Source: specs/034 FR-009
- See: B-PKG-502

### B-PKG-509: Package operations emit span, metric and structured log
Each package-boundary operation emits a span, a metric and a structured log, including on store failure.
- Why: package I/O must be observable.
- Applies to: IPackageAccess
- Checked by: test:PackageBoundaryObservabilityTests.PersistMetaAsync_EmitsSpanMetricAndStructuredLogFields; test:PackageBoundaryErrorObservabilityTests.PersistAsync_WhenStoreWriteFails_EmitsErrorMetricAndStructuredErrorLog
- Source: specs/034 FR-010
- See: observability-requirements.md

### B-PKG-510: Package writes go only to router-resolved paths
Every package-boundary write targets a path resolved by the package router.
- Why: callers cannot write outside the canonical layout.
- Applies to: IPackageAccess
- Checked by: test:PackageBoundaryAdoptionAuditTests.BoundaryOperations_OnlyWriteRouterResolvedPaths
- Source: specs/034 FR-015 (absolute/escape rejection itself has no direct test; see open question)
- See: B-PKG-506

### B-PKG-511: Config and cursors are read only through the package boundary
Migration config and cursors are read through the package boundary, with no fallback to legacy store paths.
- Why: one seam for package reads.
- Applies to: PackageMigrationConfigLoader, CheckpointingService
- Checked by: test:PackageMigrationConfigLoaderTests.LoadAsync_WhenPackageBoundaryAvailable_ReadsViaPackageBoundary; test:LegacyStateResumeCompatibilityTests.ReadCursorAsync_WhenPackageBoundaryMisses_DoesNotFallBackToLegacyStateStorePath
- Source: specs/034 FR-017
- See: B-PKG-506

### docs/specs/cli/behaviour.md

### B-CLI-501: Config is validated against the schema with JSON paths in errors
Schema validation reports unknown keys and missing required keys with their JSON path.
- Why: operators fix config before a job is queued.
- Applies to: CLI queue schema validation
- Checked by: test:SchemaValidationObservabilityTests.Validate_WithUnknownKey_LogsErrorWithJsonPathAndConstraint; test:SchemaValidationObservabilityTests.Validate_WithMissingRequired_LogsErrorWithJsonPath; test:SchemaValidationObservabilityTests.Validate_WithValidConfig_ReturnsEmptyList
- Source: specs/028 FR-006b, SC-010
- See: B-CLI-502

### B-CLI-502: An absent schema skips validation
When the schema file is absent, validation returns no errors.
- Why: a missing build artefact must not block operators.
- Applies to: CLI queue schema validation
- Checked by: test:SchemaValidationObservabilityTests.Validate_WithAbsentSchema_ReturnsEmptyList
- Source: specs/028 FR-006c (spec also requires a Warning log; not proven)
- See: B-CLI-501

### B-CLI-503: Duplicate config section paths are reported as errors
Schema generation logs an error when two options classes claim the same section path.
- Why: two bindings for one section silently conflict.
- Applies to: schema generator
- Checked by: test:SchemaGeneratorHostTests.RunAsync_DuplicateSectionPath_LogsErrorNotInformation
- Source: specs/028 FR-015 (corrected: spec says "fail"; test proves error log)
- See: R-AGT-501

### docs/specs/connectors/behaviour.md

### B-CNX-501: Simulated sources are deterministic
Simulated identity and team sources return the same data on every run.
- Why: repeatable tests without live systems.
- Applies to: Simulated connector
- Checked by: test:SimulatedIdentitySourceTests.EnumerateIdentitiesAsync_ReturnsDeterministicIdentities; test:SimulatedTeamSourceTests.EnumerateTeamsAsync_ReturnsDeterministicTeams; test:SimulatedTeamSourceTests.EnumerateTeamsAsync_ContainsDefaultTeam
- Source: specs/024 FR-I10, FR-N12, FR-020
- See: connector-rules.md rule 4

### B-CNX-502: Test projects are torn down even when tests fail
Once an ephemeral project is created, teardown is attempted whatever the test outcome.
- Why: no orphaned projects in shared organisations.
- Applies to: project lifecycle service
- Checked by: test:ProjectLifecycleServiceTests.ExecuteWithGuaranteedTeardownAsync_AttemptsTeardownWhenExecutionFails; test:ProjectLifecycleServiceTests.EphemeralLifecycle_TeardownIsAttemptedWhenTestExecutionFails
- Source: specs/036 FR-002, FR-004, FR-005
- See: B-CNX-506

### B-CNX-503: Project lifecycle works on Azure DevOps, TFS and Simulated
Each connector creates and tears down an ephemeral project.
- Why: connector parity.
- Applies to: project lifecycle services
- Checked by: test:AzureDevOpsProjectLifecycleServiceTests.CreateAndTeardown_ReturnSuccessfulLifecycleOutcomes; test:TfsProjectLifecycleServiceTests.CreateAndTeardown_ReturnSuccessfulOutcome; test:SimulatedProjectLifecycleServiceTests.CreateThenTeardown_Succeeds
- Source: specs/036 FR-006
- See: B-CNX-502

### B-CNX-504: Ephemeral project names do not collide across parallel runs
Generated project names are unique across parallel runs.
- Why: parallel CI must not share projects.
- Applies to: project lifecycle name generator
- Checked by: test:ProjectLifecycleNameGeneratorTests.Generate_CreatesCollisionResistantNamesAcrossParallelRuns
- Source: specs/036 FR-007
- See: B-CNX-505

### B-CNX-505: Each lifecycle run leaves a record
A lifecycle record captures create and teardown outcomes, blocking reasons and partial cleanup.
- Why: cleanup failures are diagnosable.
- Applies to: project lifecycle record
- Checked by: test:ProjectLifecycleRecordTests.Record_AllowsBlockingReasonAndPartialCleanupDetails; test:ProjectLifecycleRecordTests.CreateFailed_CapturesFailureReasonAndSkippedTeardown
- Source: specs/036 FR-008
- See: B-CNX-507

### B-CNX-506: Teardown refuses projects the run did not create
Teardown blocks deletion of a project not created by the current run.
- Why: never delete someone else's project.
- Applies to: project lifecycle service
- Checked by: test:ProjectLifecycleServiceTests.TeardownAsync_BlocksForeignProjectDeletion
- Source: specs/036 FR-009
- See: B-CNX-502

### B-CNX-507: Failed project creation stops the run
A failed create returns a failed record immediately and the run does not continue.
- Why: no tests against an undefined project.
- Applies to: project lifecycle services
- Checked by: test:AzureDevOpsProjectLifecycleServiceTests.Create_WhenProvisioningFails_ReturnsFailedRecordImmediately
- Source: specs/036 FR-010
- See: B-CNX-505

### B-CNX-508: Identity adapters look up target candidates by UPN and display name
Each connector's identity adapter finds target candidates by UPN (case-insensitive) and by display name.
- Why: prepare matching needs a target lookup per connector.
- Applies to: Simulated, AzureDevOps, TFS identity adapters
- Checked by: test:SimulatedIdentityAdapterTests.FindByUpnAsync_CaseInsensitive; test:SimulatedIdentityAdapterTests.FindByDisplayNameAsync_ExactMatch_ReturnsTargetCandidate; test:AzureDevOpsIdentityAdapterSystemTests.FindByUpnAsync_Live_ReturnsMatchingCandidate; test:TfsIdentityAdapterTests.FindByUpnAsync_ReturnsEmpty_AndLogsWarning
- Source: specs/038 FR-005, FR-019
- See: open question Q3

### B-CNX-509: Connectors declare board configuration capabilities
Board configuration runs only where the connector declares the capability; Simulated and Azure DevOps declare it, TFS does not and its export is skipped.
- Why: unsupported APIs are skipped explicitly, not stubbed.
- Applies to: connector capabilities, board configuration extension
- Checked by: test:ConnectorCapabilityTests.SimulatedAndAzureDevOpsConnectors_DeclareTeamAndCommentCapabilities; test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport; test:SimulatedBoardAdapterImportTests.Import_WhenCapabilityAbsent_MakesNoTargetCalls
- Source: specs/039 FR-015, FR-018
- See: open question Q3

### Rule entries (not found in guardrails)

### R-CLI-501: CLI references only Abstractions and its own client
Forbidden: the CLI project referencing agent, control-plane or connector infrastructure projects.
- Why: the CLI is a read-only client and must not run migration code in-process.
- Applies to: CLI.Migration.csproj
- Checked by: review
- Source: specs/021.2-separation-of-concerns/spec.md:68
- See: Constitution 2, ADR-0005

### R-MOD-501: Removing or renaming a transform type bumps ConfigVersion
Removing or renaming a field transform type requires a ConfigVersion increment; adding one does not.
- Why: old configs must fail clearly instead of binding wrongly.
- Applies to: FieldTransform tool, configuration
- Checked by: review
- Source: specs/022 FR-024
- See: configuration-rules.md rule 10

### R-MOD-502: User-supplied regex runs with backtracking-safe options and a timeout
Regex patterns from configuration are compiled with non-backtracking options or a match timeout.
- Why: a hostile or careless pattern must not hang a migration.
- Applies to: NodeTranslation tool, RegexField and ConditionalField transforms
- Checked by: test:NodeTranslationOptionsValidatorTests.Validate_AreaPathMapping_LookbehindPatternRejectedByRuntimeOptions_Fails (node side only)
- Source: specs/023 FR-004a; specs/022 FR-018
- See: B-MOD-513

### R-PKG-501: Packages holding credentials are access-restricted
A package containing resolved credentials is stored with access limited to the operator and the agent.
- Why: migration config carries secrets.
- Applies to: package storage (local and blob)
- Checked by: review
- Source: specs/025 FR-011
- See: security-rules.md

### R-AGT-501: Wrong options section paths fail at startup
An options class bound to a section path that is absent or misspelt fails options validation at startup.
- Why: silent defaults produce wrong migrations.
- Applies to: options registration
- Checked by: review
- Source: specs/028 FR-011
- See: B-CLI-503

### R-AGT-502: Analysers only read and write artefacts
Forbidden: an analyser calling a target system; analysers read and write package artefacts only.
- Why: analysis must be repeatable from the package alone.
- Applies to: IAnalyser implementations
- Checked by: review
- Source: specs/030 FR-008, FR-017, FR-023
- See: B-AGT-512

(R-count 6 here; the 7th in the coverage table is 022 FR-005, merged into taxonomy-naming.md:46.)

---

## 4. Backlog items (true and wanted, no proving test)

1. FieldTransform per-execution structured telemetry (022 FR-009).
2. Regex transform per-pattern timeout (022 FR-018) - pairs with R-MOD-502.
3. CalculateField expression grammar rejects non-arithmetic tokens (022 FR-013/019).
4. Transforms run before identity mapping, and node translation before transforms (022 FR-021, 035 FR-013): ordering test.
5. Iteration skip flag and descriptive fail-fast error content (023 FR-010/011).
6. WorkItems export writes referenced-paths artefact across all revisions (023 FR-015b/029, 024 FR-W01..W03, FR-N11).
7. Path logging under DataClassification.Customer (023 FR-019).
8. Teams import idempotency (024 FR-014).
9. Teams fixed extension order (024 FR-015).
10. Default team maps to target default team regardless of name (024 FR-016).
11. Unparseable migration config fails the job (025 FR-006).
12. Config read/write telemetry on net10 (025 FR-014).
13. Polymorphic endpoints as discriminated unions in schema (028 FR-004).
14. Control plane task-list persistence and unknown-TaskId tolerance via unified worker-event channel (028.1 FR-006/011/012) - re-specify against ADR-0020.
15. Link replay does not duplicate links (029 FR-012).
16. `_workitems` hyperlink rewrite (029 FR-030/031).
17. Work item type change across revisions (029 FR-033).
18. FieldTransform failure halts import (029 FR-041a, 035 FR-024).
19. Org-scope state precedence (033 FR-014).
20. Prepare checks revision folders exist per in-scope item (035 FR-005a).
21. Orchestrator call-out sequence conformance and stage markers (037 FR-010/011).
22. Board artefact path keyed by team and board name (039 FR-006).
23. Schema-absent case logs a Warning (028 FR-006c).
24. Path rejection of absolute/escaping addresses, direct test (034 FR-015).

## 5. Merge clusters

- Retry/back-off: 023 FR-022, 024 FR-018, 029 FR-040 -> connector-rules.md:21 / engineering-nonfunctional-rules.md:26.
- Zero-output warning: 029 FR-014, 030 FR-018 -> observability-requirements.md:36 (B-AGT-513 kept as proof).
- Three connectors: 024 FR-I09/N09/012, 029 FR-024 -> Constitution 10.
- Streaming: 029 FR-016, 034 FR-003 -> Constitution 4 (B-PKG-505, B-MOD-534 as proof).
- Own options slice / IAgentJobContext: 028 FR-007..009 -> configuration-rules.md / module-rules.md:10.
- IPackageAccess sole boundary: 034 FR-001/008/018 -> package-rules (seam S- entry owned by the other half / guardrail reconcile).
- Duplicate work-item import FRs: 029 FR-006..013 == 035 FR-009..012 == 037 FR-001/006 -> B-MOD-534..536.
- Node import FRs: 023, 024 N-series, 029 FR-001..005 -> B-MOD-515/518/519/521.

## 6. Open questions for Martin

- Q1. 024 FR-I02/N02/002 ("no DependsOn, operator orders modules") contradicts 028.2/029 and tests (WorkItems depends on Identities+Nodes). Confirm the old "no DependsOn" statement is dropped.
- Q2. 029 FR-034..039 (WIT pre-validate, migration comment, revision-history attachment, MaxGracefulFailures): 035 FR-028 removed comments/history from scope. Drop, or keep MaxGracefulFailures as backlog?
- Q3. TFS identity adapter returns empty with a warning (TfsIdentityAdapterTests.FindByUpnAsync_ReturnsEmpty_AndLogsWarning) and TFS board config is capability-absent. Is that an accepted capability gap, or a stub breaking Constitution 10 (needs a work item)?
- Q4. 028 FR-015 says duplicate section paths must fail generation; the test only proves an error log. Is logging enough (keep B-CLI-503 as worded) or should generation fail (change the code)?
- Q5. 025 FR-011 (credential-bearing packages access-restricted): accept R-PKG-501 wording, and is there any current enforcement?
- Q6. 028.1 control-plane task-list/bootstrap endpoints: re-express against ADR-0020 unified channel or drop entirely?
- Q7. R-CLI-501 project-reference rule: is a build-time check (architecture test) wanted so Checked by is not just "review"?
