# Reconcile: connectors (CNX), migration and work-item rules, configuration

HEAD: `eac8007b`. All paths repo-relative; `.agents/` prefix omitted for source files. IDs are provisional
(numbering to be fixed when merged with the other areas). Code paths under `src/` unless stated.

## 1. Coverage

| Source file | Statements | keep | correct | change code | drop | merge |
|---|---|---|---|---|---|---|
| 20-guardrails/domains/connector-rules.md | 18 | 5 | 4 | 4 | 3 | 2 |
| 20-guardrails/domains/migration-rules.md | 52 | 14 | 9 | 1 | 4 | 24 |
| 20-guardrails/domains/workitems-rules.md | 27 | 15 | 2 | 0 | 1 | 9 |
| 20-guardrails/domains/configuration-rules.md | 14 | 3 | 5 | 2 | 3 | 1 |
| 20-guardrails/domains/blocking-errors.md | 9 | 3 | 4 | 0 | 2 | 0 |
| 10-contracts/specs/field-transform-contract.md | 20 | 11 | 3 | 1 | 4 | 1 |
| 10-contracts/specs/import-failure-pattern-contract.md | 9 | 7 | 1 | 0 | 0 | 1 |
| 10-contracts/specs/validation-safety-contract.md | 5 | 2 | 2 | 0 | 0 | 1 |
| 30-context/domains/connector-model.md | 24 | 9 | 4 | 2 | 3 | 6 |
| 30-context/domains/identity-and-mapping.md | 19 | 8 | 5 | 0 | 2 | 4 |
| 30-context/domains/import-streaming.md | 13 | 4 | 2 | 0 | 1 | 6 |
| 30-context/domains/configuration-model.md | 16 | 9 | 2 | 0 | 2 | 3 |
| **Total** | **226** | **90** | **43** | **10** | **25** | **58** |

Most merges are the same rule stated in 2-4 of these files (streaming, staged import, layout, cursor,
identity-as-service) or in package/constitution files owned by other areas.

## 2. Statement table

Abbreviations: CR = connector-rules.md, MR = migration-rules.md, WR = workitems-rules.md, CFG = configuration-rules.md,
BE = blocking-errors.md, FT = field-transform-contract.md, IFP = import-failure-pattern-contract.md,
VS = validation-safety-contract.md, CM = connector-model.md, IM = identity-and-mapping.md, IS = import-streaming.md,
CMod = configuration-model.md.

### connector-rules.md

| Src:line | Statement | Verdict | Evidence | Target | Work item |
|---|---|---|---|---|---|
| CR:7 | Every capability implemented for Simulated, ADO, TFS (where APIs allow) | change the code | TFS lacks TeamTarget, WorkItemCommentSource, EmbeddedImageDownloader, RepoDiscoveryService, WorkItemDiscoveryService, DependencyAnalysis (class comparison of the three Infrastructure.* projects); `TfsConnectorCapabilityProvider.cs:23` returns false for every capability | R-CNX-001 (cnx/rules.md); merges CON-10 | TFS: implement team settings/iterations/members/capacity/area paths via Work client (works on TFS 2015+), comments, embedded images, team target; or record per-capability API exemption with evidence (open question Q1) |
| CR:8 | Stubs/placeholders in other connectors reject | merge | same as CON constitution item 10 | R-CON-010 | — |
| CR:9 | No deferring a connector to follow-up | drop | process rule; speckit task gating (`skill:cover-every-variant`) | — | — |
| CR:13 | Simulated source yields >=2 items per enumerate | keep | `tests/...InventoryServiceTests.cs:743 RunCaptureAsync_AllConnectorTypes_ReturnAtLeastTwoItems` | R-CNX-002 | — |
| CR:14 | Simulated deterministic from Seed | keep | SimulatedWorkItemRevisionSource (Infrastructure.Simulated/Export) seeded; MR:90 duplicate | R-CNX-003 | — |
| CR:15 | Simulated no network, no FS outside package | keep | `SimulatedEmbeddedImageDownloader.cs:34` "never makes a network call" | R-CNX-004 | — |
| CR:19 | Every ADO method calls a client from IAzureDevOpsClientFactory | correct | factory at `Infrastructure.AzureDevOps/Platform/AzureDevOpsAccess/IAzureDevOpsClientFactory.cs:26`; it is in Infrastructure, not Abstractions | R-CNX-005 | — |
| CR:20 | Pagination, never all in one call | merge | duplicate of CM:42 with exemptions | R-CNX-006 | — |
| CR:21 | Retry via IResiliencePipelineProvider, no inline retry | change the code | `IResiliencePipelineProvider` does not exist; retry is static Polly `AzureDevOpsRetryPolicy.cs:18-65`, plus inline policies in `AzureDevOpsEmbeddedImageDownloader.cs:30` and `ExportServiceCollectionExtensions.cs:137,159` | R-CNX-007 | Consolidate ADO retry on `AzureDevOpsRetryPolicy` (one seam); remove the inline Polly builders. Rule reworded to name the real seam |
| CR:22 | Honour Retry-After / X-RateLimit-* | change the code | no occurrence of `Retry-After`/`RetryAfter`/`X-RateLimit` in src; policy uses fixed 1/2/4 s (`AzureDevOpsRetryPolicy.cs:31`) | R-CNX-008 | Make sleep provider read `Retry-After` on 429/503 |
| CR:26 | TFS connectors run in TfsMigrationAgent (net481, Windows) | keep | `src/DevOpsMigrationPlatform.TfsMigrationAgent`, TfsObjectModel project | R-CNX-009 | — |
| CR:27 | TFS auth Windows Integrated, no PAT | correct | `TfsProjectLifecycleProvider.cs:127` and `TfsProjectProcessProvider.cs:51` build `VssConnection` from endpoint credentials; AuthenticationType has AccessToken and Windows only (`AuthenticationType.cs:16-22`) - need to verify whether TFS accepts AccessToken (Q3) | R-CNX-010 | — |
| CR:28 | TFS same capability surface as ADO within OM limits | merge | same as CR:7 | R-CNX-001 | — |
| CR:29 | No source-only guards on net481; guards only to prevent crashes | merge | constitution item 10 | R-CON-010 | — |
| CR:33 | Interfaces in Abstractions, impls in Infrastructure.* | correct | interfaces live in `Abstractions.Agent` (e.g. `IIdentityAdapter.cs:21`, `IConnectorCapabilityProvider.cs:11`), not `Abstractions`; `IAzureDevOpsClientFactory` lives in Infrastructure.AzureDevOps | R-CNX-011 | — |
| CR:37 | Every connector method exercised by a test | keep | Simulated tests per class under `tests/DevOpsMigrationPlatform.Infrastructure.Simulated.Tests/` | R-CNX-012 (checked by review) | — |
| CR:38 | SystemTest_AzureDevOps tagging | drop | test-tagging lives in tests/AGENTS.md and constitution item 8 (Touch = Tag) | — | — |
| CR:39 | No `Assert.IsTrue(count >= 0)` | drop | test-quality rule belongs to the test-practice skill set (`skill:remove-tests-that-protect-nothing`) | — | — |

### migration-rules.md

| Src:line | Statement | Verdict | Evidence | Target | Work item |
|---|---|---|---|---|---|
| MR:9 | Source->Files->Target; deterministic, resumable... | merge | constitution 1, 4, 5 | R-CON-001 | — |
| MR:13 | Pipeline phases | merge | lexicon term "Pipeline" | lexicon | — |
| MR:16 | Export auto-runs Inventory if `.migration/inventory.complete.json` absent | keep | `MigrationAgent/JobAgentWorker.cs:556,602`; `PackagePathRouter.cs:17` | R-MOD-001 | — |
| MR:17 | Import auto-runs Prepare if `.migration/prepare.complete.json` absent | correct | no such file; gate is `JobPhaseRecord.PrepareCompleted` in `.migration/Checkpoints/job.phase.json` (`JobAgentWorker.cs:640`, `PackagePathRouter.cs:16`) | R-MOD-002 | — |
| MR:23 | No direct Source->Target | merge | constitution 1 | R-CON-001 | — |
| MR:24 | WorkItems layout canonical; import order lexicographic | merge | WR:9-21 | R-PKG-WI-001 | — |
| MR:25 | Attachments owned by WorkItems beside revision | merge | WR:14, WR:100 | R-PKG-WI-002 | — |
| MR:26 | Import streaming one folder at a time | merge | constitution 4 | R-CON-004 | — |
| MR:27 | Forward-only project cursor under `/{org}/{project}/.migration/` | merge | `PackagePathRouter.cs:36-37` | R-PKG cursor rule (package area) | — |
| MR:28 | Determinism: stable export order, idempotent import | merge | constitution 5 | R-CON-005 | — |
| MR:34 | Package root layout (`.migration/`, org/project subtrees) | merge | package area | R-PKG (package area) | — |
| MR:37-39 | Root `.migration/` authoritative; `runs/<runId>/` audit only | merge | `PackagePathRouter.cs:22-35`; S-PKG-001/G2 | S-PKG-001/G2 | — |
| MR:43 | manifest.json contents | merge | package area | package area | — |
| MR:47 | Cursor path `{action}.{module}.cursor.json` | merge | `PackagePathRouter.cs:37` | package area | — |
| MR:48 | Cursor fields and stage enum | keep | `Abstractions.Agent/Checkpointing/CursorStage.cs:11` | R-MOD-003 | — |
| MR:49 | Resume skips folders <= lastProcessed | merge | IS:31-32 | R-MOD-004 | — |
| MR:50 | No per-work-item watermark DBs | correct | `.migration/Checkpoints/export_progress.db` exists (`PackagePathRouter.cs:19`) - it is a progress DB, not per-item watermark; reword to name the allowed stores | R-MOD-005 | — |
| MR:51 | Run folders audit-only | merge | MR:37 | S-PKG-001/G2 | — |
| MR:57 | Module MUST implement Export/Prepare/Import/ValidateAsync, DependsOn | correct | `IModule.cs` also has `SupportsInventory/Prepare/Validate` and extends `ICapture` | S-MOD-001 | — |
| MR:59 | SupportsExport/SupportsImport; InventoryModule SupportsImport=false | correct | `IModule.cs` has five Supports* flags | S-MOD-001 | — |
| MR:61 | Write only via IArtefactStore / IStateStore | correct | both now `internal` (`IArtefactStore.cs:28`, `IStateStore.cs:12`); public surface is `IPackageAccess.cs:15` | merge R-PKG-003 | — |
| MR:63 | No other module's folder, no ad-hoc IO, no live migration | keep | `test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis` (partial) | R-MOD-006 | — |
| MR:69 | Identities/ files | merge | IM:10-14 | R-MOD-ID-001 | — |
| MR:70 | ID map at root `.migration/idmap.db` or `idmap.json` | correct | `.migration/Checkpoints/idmap.db` only (`PackagePathRouter.cs:20`, `SqliteIdMapStore.cs:19`) | R-MOD-ID-004 | — |
| MR:71 | Modules use IIdentityMappingService | correct | modules use `IIdentityTranslationTool` (`Abstractions.Agent/Tools/IIdentityTranslationTool.cs:18`); IM:78 says so | merge R-MOD-ID-003 | — |
| MR:78-79 | ADO export/import: package only, WIQL at module level | keep | WorkItems selection query `WorkItems.Selection.Query` (CMod:40) | R-CNX-013 | — |
| MR:82 | TFS export by TfsMigrationAgent, same lease protocol | keep | `src/DevOpsMigrationPlatform.TfsMigrationAgent` | merge R-CNX-009 | — |
| MR:83 | Dispatch via IModule; full parity on net481 | merge | constitution 10 | R-CON-010 | — |
| MR:84 | .NET 10 host must not reference net481 / TfsMigrationAgent | keep | `ControlPlaneHost/AgentLifecycle/AgentLifecycleService.cs:113` spawns the TFS agent as a process, not a reference | R-CNX-014 | — |
| MR:85 | TFS credentials via job contract; uses IArtefactStore(FileSystemArtefactStore)/IStateStore | correct | stores are internal; TFS uses IPackageAccess | R-CNX-015 | — |
| MR:86 | TFS source with non-file:/// package URI rejected at Tier 0 | keep | needs proving test name (Q5) | R-CNX-016 | — |
| MR:89 | Simulated: same IModule architecture | keep | `SimulatedServiceCollectionExtensions.cs:57,137` registers via the same seams | R-CNX-017 | — |
| MR:90 | Simulated deterministic byte-for-byte | merge | CR:14 | R-CNX-003 | — |
| MR:91 | Field values prefixed `[SIMULATED]`; target no external writes | correct | no `[SIMULATED]` prefix found in src (grep) | drop prefix clause; keep "no external writes" in R-CNX-004 | — |
| MR:92 | Simulated emits ProgressEvent at same granularity | keep | review | R-CNX-018 | — |
| MR:93 | Identity mapping runs for Simulated; Inventory returns counts without WIQL | keep | `SimulatedIdentityAdapter` registered (`SimulatedServiceCollectionExtensions.cs:57`); `SimulatedInventoryServiceFactory.cs:101` | R-CNX-017 | — |
| MR:99-104 | WorkItems export rules (WIQL, order, folder, revision.json, attachments, comments, images) | merge | WR:9-60 | R-PKG-WI-001..006 | — |
| MR:110-120 | Staged import table | merge | WR:64-74, IS:16-25 | R-MOD-WI-001 | — |
| MR:126 | Import checks prepare.complete.json | merge | MR:17 | R-MOD-002 | — |
| MR:127 | PrepareAsync reads package, connects to target, idempotent, no source, no mapping edits | correct | reads via IPackageAccess; report path `.migration/prepare-report.json` and `.migration/Readiness/workitems-import-readiness.json` (`PackagePathRouter.cs:23,26`), not `<Module>/prepare-report.json` | R-MOD-007 | — |
| MR:128 | Blocking issue aborts Import; Migrate aborts after Prepare | keep | `test:ImportPreparerTests.PrepareAsync_ReturnsChangesRequired_WhenBlockingFindingsExist` | R-MOD-008 | — |
| MR:132-139 | Failure-pattern rules (8 bullets) | merge | IFP:15-24 is the seam | S-MOD-002 | — |
| MR:145-149 | Validation pre/post-flight lists, fail-fast | correct | `Infrastructure.Agent/Validation/PackageValidator.cs:22`; lists are narrative - keep only fail-fast | R-MOD-009 | — |
| MR:155-164 | Prohibited list (10) | merge | each duplicates an earlier MR/WR rule; becomes Forbidden bullets | see targets | — |

### workitems-rules.md

| Src:line | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| WR:9-17 | Folder tree | keep | `test:WorkItemOrchestratorFilterTests.ImportAsync_WithFilters_ProcessesRevisionsInDeterministicOrder` (order) | R-PKG-WI-001 |
| WR:19 | ticks = changedDate.Ticks | keep | as above | R-PKG-WI-001 |
| WR:20-21 | Import order lexicographic; date folders for readability | keep | IS:9-12 duplicate | R-PKG-WI-001 |
| WR:27-35 | revision.json required fields | keep | review | R-PKG-WI-003 |
| WR:37 | attachment entry fields | keep | review | R-PKG-WI-002 |
| WR:43-51 | comment.json fields | keep | review | R-PKG-WI-004 |
| WR:57 | Comments inline in WorkItems export, not a module | keep | Comments are `WorkItems.Data.Comments` (`CommentsExtensionOptionsConfig.cs:8`) | R-MOD-WI-003 |
| WR:58 | Deleted comments excluded by default | keep | review | R-MOD-WI-003 |
| WR:59 | Comment folder same date grouping | keep | review | R-PKG-WI-004 |
| WR:60 | Comments sorted by createdDate | correct | "Sorted" contradicts no-in-memory-sort; reword to "emitted in createdDate order as returned by the source" (Q6) | R-PKG-WI-004 |
| WR:66-74 | Stage table, cursor per stage | keep | `CursorStage.cs:11`; `IRevisionFolderProcessor.cs:12` | R-MOD-WI-001 |
| WR:80 | Create skip if mapped | keep | `SqliteIdMapStore.cs:101` | R-MOD-WI-002 |
| WR:81 | Fields delta unconditional | keep | review | R-MOD-WI-002 |
| WR:82 | Links add/remove vs snapshot | keep | review | R-MOD-WI-002 |
| WR:83 | Attachments skip if sha256+size match on target | correct | contradicts IS:40: target exposes no SHA; skip is via local attachment_map in idmap.db | R-MOD-WI-002 |
| WR:89-93 | Immutable package contract after release | merge | package versioning rule | package area |
| WR:99-106 | Prohibited (8) | merge | Forbidden bullets of R-PKG-WI-001..004, R-MOD-WI-001, R-CON-004 | — |
| WR:106 | Never modify revision.json during import | keep | constitution 2 covers package writes only by agents; this narrows it | R-MOD-WI-001 Forbidden |
| WR:3 | "Reject code that violates" | drop | every rule blocks (format §1) | — |

### configuration-rules.md

| Src:line | Statement | Verdict | Evidence | Target | Work item |
|---|---|---|---|---|---|
| CFG:7 | IOptions<T> only; no GetValue/indexer in module or connector code | keep | `GetValue` only in hosts: `CLI.Migration/MigrationPlatformHost.cs:65`, `ControlPlaneHost/AgentLifecycle/AgentLifecycleService.cs:68` - outside module/connector scope | R-PLT-CFG-001 | — |
| CFG:8 | Options classes use init-only setters | change the code | 41 `{ get; set; }` vs 66 `{ get; init; }` in `Abstractions/Options/`; e.g. `MigrationPlatformOptions.cs:46` | R-PLT-CFG-002 | Convert remaining setters to init or record a binder exception (Q7) |
| CFG:9 | Options registered with schema generator | correct | generator project `src/DevOpsMigrationPlatform.SchemaGenerator`; `FieldTransformOptions : IConfigSection` (`FieldTransformOptions.cs:13`) | R-PLT-CFG-003 | — |
| CFG:13 | No environment-name branching | change the code | `ControlPlaneHost/Program.cs:88` `IsDevelopment()` | R-PLT-CFG-004 | Remove or confine to host dev tooling; scope rule to agent/modules/connectors (Q8) |
| CFG:14 | Environment.Type Standalone/Hosted; new values need amendment | correct | `EnvironmentType` used `ControlPlaneCommandBase.cs:22-23`; "guardrail amendment" is process -> drop clause | R-PLT-CFG-005 | — |
| CFG:18 | Source.Type known; adding needs schema + capabilities-guide | correct | doc-update clause goes to speckit docs-check | R-PLT-CFG-006 | — |
| CFG:19 | Target.Type known | merge | R-PLT-CFG-006 | R-PLT-CFG-006 | — |
| CFG:20 | Auth supports AccessToken, Windows, ManagedIdentity | correct | `AuthenticationType.cs:16-22` = None, AccessToken, Windows; no ManagedIdentity anywhere in src | R-PLT-CFG-007 | (Q4: build ManagedIdentity or drop) |
| CFG:24 | Sensible defaults; required fields fail fast at startup | keep | `MigrationPlatformOptionsValidator.cs:16` (ValidateOnStart) | R-PLT-CFG-008 | — |
| CFG:25 | Unknown ConfigVersion fails with upgrade message | keep | `test:ConfigVersionGateTests.Validate_ConfigVersion1_FailsWithUpgradeInstructions` | R-PLT-CFG-009 | — |
| CFG:29 | Schema change -> migration.schema.json updated | correct | schema is generated at build (CMod:63) - becomes build check | R-PLT-CFG-003 | — |
| CFG:30 | Breaking change needs version bump + upgrader | correct | ADR-0028: hard cutover with rewrite message, no upgrader (CMod:62) | R-PLT-CFG-010 | — |
| CFG:31 | Every property in docs/configuration-reference.md | drop | doc sync is speckit docs-check | — | — |
| CFG:35 | CLI options documented in cli-guide and cli-commands.md | drop | same; cli area | — | — |

### blocking-errors.md

| Src:line | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| BE:3 | Blocking errors halt; no catch-and-continue, no log-only | keep | `test:QueueCommandTests.Queue_Import_ADO_Fixture_FieldMissing_WritesErrorsJson` | R-AGT-ERR-001 |
| BE:5 | JobPlanExecutor writes errors.json to package root | correct | class is `JobPlanOrchestrator` (`Infrastructure.Agent/Context/JobPlanOrchestrator.cs:1215`); path is `.migration/errors.json` (`PackagePathRouter.cs:27`). Note CLI reads `<root>/errors.json` (`QueueCommand.cs:244`) - mismatch, Q9 | R-AGT-ERR-002 |
| BE:11 | Let exception propagate | merge | BE:3 | R-AGT-ERR-001 |
| BE:12 | Orchestrator catches non-cancellation, writes errors, marks Failed | correct | `JobPlanOrchestrator.cs:1096-1120` | R-AGT-ERR-002 |
| BE:13 | Failed cascades to dependents | keep | `JobTask.DependsOn` (`Abstractions/ControlPlaneApi/JobTask.cs:83`); `JobPlanOrchestrator.cs:91` | R-AGT-ERR-002 |
| BE:14-28 | errors.json format | correct | move to PKG file-format seam; verify field names in writer at `JobPlanOrchestrator.cs:1215` | S-PKG-ERR-001 |
| BE:37-40 | Prohibited patterns | keep | Forbidden bullets | R-AGT-ERR-001 |
| BE:46-49 | Known blocking error catalogue (TF51005, VS30063) | keep | test above (FieldMissing) | R-CNX-019 |
| BE:55-59 | How to add entries | drop | process -> speckit |

### field-transform-contract.md

| Src:line | Statement | Verdict | Evidence | Target | Work item |
|---|---|---|---|---|---|
| FT:9-15 | Seam surface list | correct | `IFieldTransformTool.cs:12` exists; `IFieldTransformFailureBehaviour` does not | S-MOD-FT-001 | — |
| FT:20-24 | ApplyTransforms / IsEnabledForPhase | keep | `IFieldTransformTool.cs` | S-MOD-FT-001 |
| FT:28-30 | IFieldTransform Type discriminator; no in-place mutation | keep | `FieldTransformFactory.cs` | S-MOD-FT-001 |
| FT:34-55 | Failure behaviour Skip/Error/ResetValue, classes, factory wiring | change the code | no `FailureRule`, `SkipOnFailure`, `ErrorOnFailure`, `ResetToValueOnFailure` in src (grep "FailureBehaviour|FailureRule|OnFailure" empty); `FieldTransformRuleOptions.cs` has no FailureRule | S-MOD-FT-001/G4 | Implement failure policy or drop from contract (Q2) |
| FT:61-75 | Root section `MigrationPlatform:Tools:FieldTransform`, `FieldTransformOptions` | keep | `Abstractions/Options/FieldTransformOptions.cs:13` | S-MOD-FT-001 |
| FT:79-84 | Group shape | keep | `FieldTransformGroupOptions.cs:11` | S-MOD-FT-001 |
| FT:88-95 | Rule shape | correct | add `FormatString`; remove `FailureRule` (`FieldTransformRuleOptions.cs`) | S-MOD-FT-001 |
| FT:104-112 | WorkItems extension toggle `...:Extensions:FieldTransform`, `FieldTransformExtensionOptions` | correct | v2 removed `Extensions` (CMod:44); class not found; now under `Modules:WorkItems:Processing` (Q2 confirm key) | S-MOD-FT-001 |
| FT:116 | Pipeline in configured order | keep | `FieldTransformPipeline.cs:37` | S-MOD-FT-001 |
| FT:117 | Enabled/ApplyTo gate execution | keep | `FieldTransformRuleOptions.cs` | S-MOD-FT-001 |
| FT:118 | Identity fields protected | keep | `FieldTransformFactory.cs:25` | S-MOD-FT-001 |
| FT:119 | Unknown transform type is hard config error | keep | `FieldTransformOptionsValidator.cs:17` | S-MOD-FT-001 |
| FT:120-122 | Startup validation | keep | `test:FieldTransformOptionsValidatorTests.Validate_ValidRuleWithValidPattern_Succeeds` | S-MOD-FT-001 |
| FT:123 | Tag dedup post-pass | keep | review | S-MOD-FT-001 |
| FT:127-131 | Spans/logs/metrics | keep | `FieldTransformPipeline.cs:37` | S-MOD-FT-001 |
| FT:135-137 | Governance classes | drop | process -> speckit consent | — |
| FT:3 | "Canonical contract" | drop | header | — |
| FT:57 | "authoritative in .agents" | drop | superseded by docs/specs | — |
| FT:97 | Options name drift note | merge | FT:34 work item | S-MOD-FT-001 |

### import-failure-pattern-contract.md

| Src:line | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| IFP:7-11 | Surface types | keep | `Abstractions.Agent/WorkItems/IImportFailurePattern.cs:13`, `ImportFailureSeverity.cs:9`, `WorkItemsPrepareReadinessResult.cs:9` | S-MOD-002 |
| IFP:15 | Ordered patterns in PrepareAsync | keep | `ImportPreparer.cs:59` | S-MOD-002 |
| IFP:16 | One pattern many findings | keep | `test:NodePathValidatorTests.EvaluateAsync_ReturnsBlockingFindings_WhenDistinctPathsAreMissingOnTarget` | S-MOD-002 |
| IFP:17-19 | Exactly Ready / ChangesRequired | keep | `WorkItemsPrepareReadinessResult.cs:12` | S-MOD-002 |
| IFP:20 | Blocking -> ChangesRequired | keep | `test:ImportPreparerTests.PrepareAsync_ReturnsChangesRequired_WhenBlockingFindingsExist` | S-MOD-002 |
| IFP:21 | Warning non-blocking | keep | `test:PrepareFeaturesDslTests.ShouldReportWarningReadiness` | S-MOD-002 |
| IFP:22 | Finding fields | correct | verify names on `ImportFailureFinding` (Q10) | S-MOD-002 |
| IFP:23 | Deterministic, package-driven, idempotent | keep | MR:139 adds "no source calls" | S-MOD-002 |
| IFP:24 | New classes via new pattern | merge | MR:138 | S-MOD-002 |

### validation-safety-contract.md

| Src:line | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| VS:7-10 | Surface | correct | `PackageValidator.cs:22` implements `IPackageValidator`; `PackageConfigNotFoundException.cs:14` in Abstractions.Storage | S-MOD-003 |
| VS:14 | Validate before/after transitions | keep | review | S-MOD-003 |
| VS:15 | Failures surfaced as execution failure | keep | review | S-MOD-003 |
| VS:16 | Invalid inputs fail fast, observable | merge | R-PLT-CFG-008 | R-PLT-CFG-008 |
| VS:24,29 | Diagram uses IArtefactStore | correct | read through IPackageAccess (ADR-0016); event via `POST /workers/{workerId}/events` already correct (ADR-0020) | S-MOD-003 |

### connector-model.md

| Src:line | Statement | Verdict | Evidence | Target | Work item |
|---|---|---|---|---|---|
| CM:7-13 | Three variants table | keep | lexicon | lexicon "Connector" | — |
| CM:17-18 | Source vs target connector | keep | lexicon | lexicon | — |
| CM:20 | All source connectors have three variants | change the code | TFS has no WorkItemCommentSource, RepoDiscoveryService (class comparison) | R-CNX-001 | as CR:7 |
| CM:21 | TFS target gaps not permanent | merge | R-CNX-001 | R-CNX-001 | — |
| CM:25 | Only IAzureDevOpsClientFactory creates clients; no direct VssConnection | correct | `new VssConnection` also in TFS `TfsProjectLifecycleProvider.cs:127`, `TfsProjectProcessProvider.cs:51`; scope rule to ADO projects | R-CNX-005 | — |
| CM:29-35 | IIdentityAdapter, three impls, Composite dispatch | keep | `CompositeIdentityAdapter.cs:20`; registrations `ExportServiceCollectionExtensions.cs:84`, `SimulatedServiceCollectionExtensions.cs:57`, `TfsObjectModelModuleServiceExtensions.cs:53` | S-CNX-001 | — |
| CM:33 | TFS identity adapter returns empty + warning, "not a stub" | change the code | `TfsIdentityAdapter.cs:36-54`; TFS IMS supports `ReadIdentity(IdentitySearchFactor.AccountName / DisplayName)` | S-CNX-001/G3 | Implement via IIdentityManagementService (Q1) |
| CM:39-47 | Key rules list | merge | CR:13-33 | R-CNX-002..011 | — |
| CM:51-54 | ConnectorCapability enum + provider; gate with Has() | keep | `ConnectorCapability.cs:13`, `IConnectorCapabilityProvider.cs:11` | S-CNX-002 | — |
| CM:58-68 | Capability matrix | correct | TFS column true to code (`TfsConnectorCapabilityProvider.cs:23`); but the gaps breach constitution 10 | S-CNX-002 + Q1 | — |
| CM:70-72 | History of ADR-0024 | drop | history | — | — |
| CM:74-75 | BoardConfigSkipped event, no artefact, no error | keep | `BoardConfigTeamExtension.cs:103`; `test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport` | B-MOD-001 | — |
| CM:79-81 | Explicit registration; unregistered = false | keep | review | S-CNX-002/G2 | — |
| CM:85-98 | Pagination exemptions table | correct | move table to ADR-0024 reference; keep rule + "call site carries exemption comment" | R-CNX-006 | — |
| CM:102 | SimulatedDependencyDiscoveryServiceFactory TryAdd; empty links | keep | `SimulatedServiceCollectionExtensions.cs:133-137`; `test` class `SimulatedDependencyDiscoveryServiceFactoryTests` | R-CNX-020 | — |
| CM:3 | pointer to guide | drop | — | — | — |
| CM:89-94 rows | each exemption | merge | ADR-0024 | ADR-0024 | — |

### identity-and-mapping.md

| Src:line | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| IM:5 | Identity is cross-cutting | keep | `IIdentityTranslationTool.cs:18` | R-MOD-ID-003 |
| IM:10-24 | Identities/ files and owners | correct | prepare report path is `.migration/prepare-report.json` per router (`PackagePathRouter.cs:23`) - confirm whether Identities writes its own (Q10) | R-MOD-ID-001 |
| IM:22,57 | mapping.json never modified by Prepare | keep | review | R-MOD-ID-002 |
| IM:31-33 | idmap.db under `.migration/Checkpoints/`, tables | correct | `SqliteIdMapStore.cs:71`; table columns are `(source_id, target_id)`, not with revision_index (`SqliteIdMapStore.cs:112`) | R-MOD-ID-004 |
| IM:36 | Both tables INSERT OR IGNORE | correct | `SqliteIdMapStore.cs:112` uses INSERT OR REPLACE for single writes, `:158` OR IGNORE for seeding | R-MOD-ID-004 |
| IM:38 | Seeded from target with WorkItemResolutionStrategy (TargetField/TargetHyperlink) | keep | `WorkItemResolutionStrategyOptionsConfig.cs:12` | R-MOD-ID-005 |
| IM:40 | agent.lock beside idmap.db, second agent fails fast | keep | `PackagePathRouter.cs:21` | R-PKG lock rule (package area) |
| IM:44-46 | Resolution order; unresolved does not fail import | correct | contradicts IM:59 (unresolved after review blocks Import); four-step order at IM:76 is current | R-MOD-ID-006 |
| IM:52-58 | Prepare reads descriptors, queries target, writes report | keep | `IdentitiesOrchestrator.cs:506` | R-MOD-ID-006 |
| IM:59 | Unresolved after review blocks Import | keep | Q11 confirm proving test | R-MOD-ID-006 |
| IM:63 | No module does its own resolution | merge | MR:71 | R-MOD-ID-003 |
| IM:63 | IdentitiesModule export completes before other import | keep | `IModule.DependsOn` | R-MOD-ID-007 |
| IM:71-74 | Four abstractions table | keep | files cited exist (`IIdentityTranslationTool.cs:18`, `IIdentityMatchingStrategy.cs:34`, `IIdentityAdapter.cs:21`) | S-MOD-ID-001 |
| IM:71 | "Renamed from IIdentityLookupTool" | drop | history | — |
| IM:65 | "(spec 038)" heading | drop | history | — |
| IM:76 | Four-step order, ambiguity unresolved | keep | review | S-MOD-ID-001/G2 |
| IM:78 | IIdentityMappingService internal to orchestrator | keep | `IIdentityMappingService.cs:10` | S-MOD-ID-001 |
| IM:28 | Source IDs not 1:1 | merge | lexicon | lexicon |
| IM:3 | "## 8." numbering | merge | — | — |

### import-streaming.md

| Src:line | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| IS:5 | Forward-only streaming, no DB | correct | idmap.db and export_progress.db exist; reword "no database for ordering" | R-CON-004 merge |
| IS:9-12 | Enumeration order | merge | WR:20 | R-PKG-WI-001 |
| IS:16-25 | Stage table | merge | WR:66 | R-MOD-WI-001 |
| IS:27 | Stage labels shared with cursor | keep | `CursorStage.cs` | R-MOD-WI-001 |
| IS:31 | Failure halts that folder | keep | review | R-MOD-WI-001 |
| IS:32 | Resume from failed stage | merge | MR:49 | R-MOD-004 |
| IS:33 | Stages idempotent | merge | WR:80-83 | R-MOD-WI-002 |
| IS:37 | Stage A uses idmap | keep | `SqliteIdMapStore.cs:101` | R-MOD-WI-002 |
| IS:38-39 | B no-op repeat; C query existing links | keep | review | R-MOD-WI-002 |
| IS:40 | Attachment idempotency via local attachment_map | correct | key is `(source_attachment_id, target_attachment_url)` per `AttachmentMapEntry.cs:8`, not `(workItemId, revisionIndex, relativePath)` - verify (Q10) | R-MOD-WI-002 |
| IS:44-45 | Non-negotiables | merge | constitution 4 | R-CON-004 |
| IS:46 | pointer | drop | — | — |

### configuration-model.md

| Src:line | Statement | Verdict | Evidence | Target |
|---|---|---|---|---|
| CMod:7-19 | Top-level shape | keep | `MigrationPlatformOptions.cs:17` | S-PLT-CFG-001 |
| CMod:25 | ConfigVersion "2.0" required, v1 rejected | keep | `test:ConfigVersionGateTests.Load_V1Config_FailsWithUpgradeInstructions` | R-PLT-CFG-009 |
| CMod:26-31 | Section purposes | keep | `MigrationPlatformOptions.cs` | S-PLT-CFG-001 |
| CMod:35-42 | Three-aspect module anatomy | keep | `IModuleContract.cs:46`; `CommentsExtensionOptionsConfig.cs:8` | R-PLT-CFG-011 |
| CMod:44-51 | Legacy Scope/Extensions rejected at load and ValidateOnStart | keep | `ConfigurationService.cs:67`; `test:ConfigVersionGateTests.Load_V2ConfigWithStrayLegacyKeys_NamesTheKeys` | R-PLT-CFG-009 |
| CMod:51 | No legacy shim | keep | same | R-PLT-CFG-009 Forbidden |
| CMod:55 | `$ENV:VARNAME` resolution | keep | `AzureDevOpsEndpointOptions.cs:16-19` | R-PLT-CFG-012 |
| CMod:56 | Auth types incl. ManagedIdentity | correct | enum has None/AccessToken/Windows | R-PLT-CFG-007 |
| CMod:57 | Windows is TFS-only | keep | Q3 | R-PLT-CFG-007 |
| CMod:61 | IOptions only | merge | CFG:7 | R-PLT-CFG-001 |
| CMod:62 | ConfigVersion bump; hard cutover | merge | CFG:30 | R-PLT-CFG-010 |
| CMod:63 | Schema generated from options at build | keep | `src/DevOpsMigrationPlatform.SchemaGenerator` | R-PLT-CFG-003 |
| CMod:64 | No undocumented properties | drop | docs-check | — |
| CMod:65 | New modules declare anatomy via IModuleContract | keep | `IModuleContract.cs:46` | R-PLT-CFG-011 |
| CMod:3 | pointer | drop | — | — |
| CMod:44 "removed in 2.0" | history | correct | present tense in R-PLT-CFG-009 | — |

## 3. Proposed entries

### docs/specs/connectors/rules.md

```markdown
### R-CNX-001: Every connector capability exists for all three connectors

Each source and target capability has a Simulated, AzureDevOpsServices and TeamFoundationServer implementation that calls the real system API. A reduced result is allowed only where the API has no such operation, and that exemption is recorded with evidence.

- **Why:** a capability that works on one connector only breaks migrations from the others.
- **Applies to:** system:connectors
- **Checked by:** skill:cover-every-variant
- **Source:** ADR-0013, ADR-0018
- **See:** R-CON-010, S-CNX-002
- **Forbidden:** stubs, placeholders, null adapters or capability flags set to false where the TFS API supports the operation.

### R-CNX-002: Simulated sources yield at least two items

Every Simulated source yields at least two items per enumeration.

- **Why:** an empty source makes downstream tests pass without testing anything.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** test:InventoryServiceTests.RunCaptureAsync_AllConnectorTypes_ReturnAtLeastTwoItems
- **Source:** ADR-0013

### R-CNX-003: Simulated output is deterministic from its seed

The same seed and item count produce the same package byte for byte.

- **Why:** tests and resume checks compare package output across runs.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** review
- **Source:** ADR-0013

### R-CNX-004: Simulated connectors stay in process

Simulated connectors make no network calls, touch no filesystem outside the package, and the Simulated target accepts items without external writes.

- **Why:** the Simulated connector is the offline test double for the whole pipeline.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** review
- **Source:** ADR-0013

### R-CNX-005: Azure DevOps clients come from IAzureDevOpsClientFactory

Every method in an AzureDevOpsServices connector calls the API through a client obtained from `IAzureDevOpsClientFactory`.

- **Why:** one factory owns credentials, connection reuse and retry.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/**`
- **Checked by:** review
- **Source:** ADR-0013
- **Forbidden:** `new VssConnection` outside `AzureDevOpsClientFactory`; hard-coded results that do not call the API.

### R-CNX-006: List operations page through results

Connector list operations request results page by page. An endpoint with no paging parameters is listed in ADR-0024 and its call site carries a matching exemption comment.

- **Why:** unbounded list calls fail on large organisations and break streaming.
- **Applies to:** system:connectors
- **Checked by:** review
- **Source:** ADR-0024
- **See:** R-CON-004

### R-CNX-007: Azure DevOps retry goes through AzureDevOpsRetryPolicy

Transient Azure DevOps failures are retried with exponential back-off through `AzureDevOpsRetryPolicy`.

- **Why:** one retry policy keeps back-off behaviour consistent and testable.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/**`
- **Checked by:** review
- **Source:** ADR-0017
- **Forbidden:** retry policies built inline in connector classes.

### R-CNX-008: Retry honours server throttling headers

When the API returns `Retry-After`, the retry waits at least that long before the next attempt.

- **Why:** ignoring throttling extends the throttle window and can get the identity blocked.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/**`
- **Checked by:** backlog item (no test; code does not honour it yet)
- **Source:** ADR-0013

### R-CNX-009: TFS connectors run only in the TFS agent

TeamFoundationServer connectors target net481 and run in `TfsMigrationAgent`, which uses the same lease protocol as `MigrationAgent`.

- **Why:** the TFS Object Model exists only on .NET Framework on Windows.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.TfsObjectModel/**`, `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** build:TargetFramework net481
- **Source:** ADR-0018

### R-CNX-010: TFS connectors authenticate with the job's credentials

TeamFoundationServer connectors receive credentials only through the job contract and use Windows integrated authentication.

- **Why:** on-premises TFS is secured by the Windows domain.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.TfsObjectModel/**`
- **Checked by:** review
- **Source:** ADR-0018

### R-CNX-011: Connector interfaces live in the abstractions projects

Connector interfaces are declared in `DevOpsMigrationPlatform.Abstractions.Agent` and implemented in `DevOpsMigrationPlatform.Infrastructure.*` projects.

- **Why:** modules depend on the abstraction and never on a connector project.
- **Applies to:** system:connectors
- **Checked by:** review
- **Source:** ADR-0017

### R-CNX-012: Every connector method has a test

Each public connector method is exercised by at least one test.

- **Why:** untested connector methods hide stubs.
- **Applies to:** system:connectors
- **Checked by:** review
- **Source:** ADR-0013

### R-CNX-013: Export selection is module configuration

The AzureDevOpsServices export reads its work-item selection from the module's `Selection` configuration and writes only to the package.

- **Why:** selection belongs to the module so every connector honours it the same way.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/**`
- **Checked by:** review
- **Source:** ADR-0028
- **See:** R-CON-001

### R-CNX-014: .NET 10 hosts never reference .NET Framework projects

.NET 10 hosts start the TFS agent as a separate process and never reference `TfsMigrationAgent` or any net481 project.

- **Why:** a project reference would break the build and the runtime isolation.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlaneHost/**`, `src/DevOpsMigrationPlatform.CLI.Migration/**`, `src/DevOpsMigrationPlatform.MigrationAgent/**`
- **Checked by:** build:project references
- **Source:** ADR-0018

### R-CNX-015: The TFS agent reaches the package through IPackageAccess

The TFS agent reads and writes the package only through `IPackageAccess`.

- **Why:** both agents must share one package boundary.
- **Applies to:** `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis
- **Source:** ADR-0016
- **See:** R-PKG-003

### R-CNX-016: TFS sources need a local package

A job with `Source.Type` TeamFoundationServer and a package URI that is not `file:///` is rejected before any task runs.

- **Why:** the TFS agent writes only to local disk.
- **Applies to:** system:agent
- **Checked by:** review (proving test to be named, Q5)
- **Source:** ADR-0018

### R-CNX-017: The Simulated connector uses the same seams as real connectors

The Simulated connector registers through the same module, identity and package seams as real connectors; Inventory returns counts from configuration.

- **Why:** a bypass would let tests pass on paths that production never takes.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** review
- **Source:** ADR-0017

### R-CNX-018: Simulated progress matches real granularity

Simulated sources and targets emit progress events at the same granularity as real connectors.

- **Why:** UI and telemetry tests depend on realistic event streams.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** review
- **Source:** ADR-0020

### R-CNX-019: Known blocking API errors propagate

`TF51005` (missing field in the target) and `VS30063` (authentication failed) are never caught in connector code.

- **Why:** either error makes the whole import invalid.
- **Applies to:** system:connectors
- **Checked by:** test:QueueCommandTests.Queue_Import_ADO_Fixture_FieldMissing_WritesErrorsJson
- **Source:** review
- **See:** R-AGT-ERR-001

### R-CNX-020: Simulated dependency analysis yields no links

`AddSimulatedDependencyAnalysis` registers `SimulatedDependencyDiscoveryServiceFactory` with `TryAddSingleton`, so an Azure DevOps factory wins, and the Simulated analysis returns no links.

- **Why:** dependency analysis must run offline without overriding the real connector.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Simulated/**`
- **Checked by:** test:SimulatedDependencyDiscoveryServiceFactoryTests (method to name)
- **Source:** review
```

### docs/specs/connectors/contracts.md

```markdown
### S-CNX-001: Identity adapter

The connector-specific query of the live target tenant during Prepare.

- **Owner:** system:connectors, `src/DevOpsMigrationPlatform.Abstractions.Agent/Identity/IIdentityAdapter.cs`
- **Consumers:** system:modules (IdentitiesOrchestrator.PrepareAsync)
- **Kind:** in-process interface
- **Surface:** `IIdentityAdapter.FindByUpnAsync`, `IIdentityAdapter.FindByDisplayNameAsync`, `CompositeIdentityAdapter`, `AddIdentityAdapter<T>(connectorType)`
- **Guarantees:**
  1. `CompositeIdentityAdapter` dispatches on the target connector type; each connector registers one adapter with `AddIdentityAdapter<T>`.
  2. Each adapter lives in its own connector project; no `#if` guards.
  3. An adapter never throws for an unsupported query; it returns no candidates and logs a structured warning.
- **Forbidden:** calls to the adapter outside Prepare.
- **Checked by:** test:SimulatedIdentityAdapterTests (method to name)
- **Source:** ADR-0024

### S-CNX-002: Connector capabilities

Each connector declares which optional capabilities it supports; extensions gate on the declaration.

- **Owner:** system:connectors, `src/DevOpsMigrationPlatform.Abstractions.Agent/IConnectorCapabilityProvider.cs`
- **Consumers:** system:modules (team and comment extensions)
- **Kind:** in-process interface
- **Surface:** `ConnectorCapability` (BoardConfig, Backlogs, TaskboardColumns, TeamSettings, TeamIterations, TeamMembers, TeamCapacity, TeamAreaPaths, WorkItemComments), `IConnectorCapabilityProvider.Has`
- **Guarantees:**
  1. Extensions check `Has(capability)` before calling an optional connector seam.
  2. A connector registers its capabilities explicitly at startup; an unregistered capability is false.
- **Forbidden:** null checks or try/catch to detect a capability.
- **Checked by:** test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport
- **Source:** ADR-0024
- **See:** R-CNX-001
```

### docs/specs/modules/rules.md

```markdown
### R-MOD-001: Export runs Inventory first when it has not completed

Export runs Inventory when `.migration/inventory.complete.json` is absent.

- **Why:** export scope comes from the inventory.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/**`
- **Checked by:** review
- **Source:** ADR-0010

### R-MOD-002: Import runs Prepare first when it has not completed

Import runs Prepare when the job phase record in `.migration/Checkpoints/job.phase.json` has `PrepareCompleted` false.

- **Why:** import must never start against an unchecked target.
- **Applies to:** `src/DevOpsMigrationPlatform.MigrationAgent/**`
- **Checked by:** review
- **Source:** ADR-0010

### R-MOD-003: Cursor stages are a fixed set

A work-item cursor records `lastProcessed`, `stage` (CreatedOrUpdated, AppliedFields, AppliedLinks, UploadedAttachments, Completed) and `updatedAt` in UTC.

- **Why:** resume needs to know the folder and the stage within it.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions.Agent/Checkpointing/**`
- **Checked by:** review
- **Source:** ADR-0003

### R-MOD-004: Resume restarts at the failed stage

On resume, folders up to `lastProcessed` are skipped and a folder whose stage is not Completed restarts at its recorded stage.

- **Why:** repeating completed stages wastes calls and risks duplicates.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** ADR-0003, ADR-0010

### R-MOD-005: Progress state lives only in the package's .migration folders

Modules keep progress only in cursors and the `.migration/Checkpoints/` stores (`idmap.db`, `export_progress.db`, `job.phase.json`).

- **Why:** hidden state elsewhere breaks portable resume.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** ADR-0003
- **Forbidden:** per-work-item watermark databases.

### R-MOD-006: Modules touch only their own package content

A module reads and writes only its own folder through package access and never migrates live from source to target.

- **Why:** module isolation keeps phases independently resumable.
- **Applies to:** system:modules
- **Checked by:** test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis
- **Source:** ADR-0005, ADR-0016

### R-MOD-007: Prepare reads the package and the target, never the source

`PrepareAsync` reads the package, queries the target, writes its readiness report and is idempotent.

- **Why:** Prepare must be repeatable after operator fixes without touching the source.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** ADR-0010
- **Forbidden:** source-system calls in Prepare; edits to operator-owned mapping files.

### R-MOD-008: A blocking Prepare finding stops Import

Import does not start while Prepare readiness is ChangesRequired, and Migrate stops after Prepare.

- **Why:** a blocked import would write partial data to the target.
- **Applies to:** system:modules
- **Checked by:** test:ImportPreparerTests.PrepareAsync_ReturnsChangesRequired_WhenBlockingFindingsExist
- **Source:** ADR-0010
- **See:** S-MOD-002

### R-MOD-009: Validation fails fast

Package validation stops the run on the first failure unless configuration says otherwise.

- **Why:** continuing on an invalid package corrupts the target.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Validation/**`
- **Checked by:** review
- **Source:** review
- **See:** S-MOD-003

### R-MOD-WI-001: Work items import in four ordered stages

Each revision folder passes CreatedOrUpdated, AppliedFields, AppliedLinks and UploadedAttachments in order, then Completed, with the cursor written after each stage.

- **Why:** stage cursors make a crash resume exactly where it stopped.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/**`
- **Checked by:** review
- **Source:** ADR-0003
- **Forbidden:** skipping or reordering stages; changing `revision.json` during import.

### R-MOD-WI-002: Every import stage is idempotent

Stage A reuses a mapped target ID, B reapplies the same fields, C adds only missing links and removes links it added that left the snapshot, D skips attachments recorded in the attachment map.

- **Why:** resume repeats the interrupted stage.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/**`
- **Checked by:** test:WorkItemOrchestratorFilterTests.ImportAsync_WithMixedMappedUnmappedAndStaleMappings_UsesDeterministicOutcomes
- **Source:** ADR-0003

### R-MOD-WI-003: Comments are part of the WorkItems module

Comments are exported inline by the WorkItems module, deleted comments excluded by default.

- **Why:** comments share the parent revision's ordering and resume.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/**`
- **Checked by:** review
- **Source:** ADR-0028
- **Forbidden:** a separate comments or embedded-images `IModule`.

### R-MOD-ID-001: Identities folder holds descriptors, mapping and unresolved lists

`Identities/` holds `descriptors.jsonl`, operator-owned `mapping.json` and `unresolved.json`.

- **Why:** operators review and correct identity mapping in the package.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** review

### R-MOD-ID-002: Prepare never edits mapping.json

`mapping.json` is written only by the operator.

- **Why:** operator corrections must survive every Prepare rerun.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** review

### R-MOD-ID-003: Modules translate identities through IIdentityTranslationTool

Modules and extensions translate identities only through `IIdentityTranslationTool`.

- **Why:** one translation seam keeps resolution consistent across modules.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** ADR-0017
- **See:** S-MOD-ID-001

### R-MOD-ID-004: Work item and attachment IDs map in idmap.db

`.migration/Checkpoints/idmap.db` holds `work_item_map (source_id, target_id)` and `attachment_map`.

- **Why:** source IDs never equal target IDs and resume must find earlier writes.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems/Identity/**`
- **Checked by:** test:SqliteIdMapStoreTests.SeedWorkItemMappingsAsync_WhenDuplicateCandidatesExist_UsesDeterministicFirstMapping
- **Source:** ADR-0003

### R-MOD-ID-005: The ID map is seeded from the target when a resolution strategy is set

When `WorkItems.Processing.WorkItemResolutionStrategy` is TargetField or TargetHyperlink, import seeds the ID map from the target at startup.

- **Why:** reruns into a populated target must find work items already created.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** ADR-0028

### R-MOD-ID-006: Identities resolve in four steps; unresolved ones block import

Prepare resolves by mapping.json, then UPN, then display name, recording ambiguous or failed matches as unresolved; any identity still unresolved after operator review blocks Import.

- **Why:** wrong attribution in the target cannot be undone.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** review
- **See:** S-MOD-ID-001

### R-MOD-ID-007: Identities export before other modules import

Other modules declare a dependency on the Identities module.

- **Why:** translation reads the Prepare cache built from Identities.
- **Applies to:** system:modules
- **Checked by:** review
- **Source:** review
```

### docs/specs/modules/contracts.md

```markdown
### S-MOD-001: Module

The contract every migration module implements.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/Modules/IModule.cs`
- **Consumers:** system:agent (JobPlanOrchestrator)
- **Kind:** in-process interface
- **Surface:** `ExportAsync`, `PrepareAsync`, `ImportAsync`, `ValidateAsync`, `DependsOn`, `SupportsExport`, `SupportsInventory`, `SupportsPrepare`, `SupportsImport`, `SupportsValidate`
- **Guarantees:**
  1. A module whose Supports flag is false is left out of that phase's task plan.
  2. Dependencies are declared in `DependsOn`.
- **Checked by:** review
- **Source:** ADR-0017

### S-MOD-002: Import failure patterns

Composable Prepare-time readiness checks for import.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/WorkItems/IImportFailurePattern.cs`
- **Consumers:** system:modules (WorkItems PrepareAsync), system:cli
- **Kind:** in-process interface
- **Surface:** `IImportFailurePattern`, `ImportFailurePatternContext`, `ImportFailureFinding`, `ImportFailureSeverity`, `WorkItemsPrepareReadinessResult`
- **Guarantees:**
  1. Prepare evaluates patterns in order; one pattern may emit many findings.
  2. Readiness is exactly Ready or ChangesRequired; any Blocking finding gives ChangesRequired.
  3. Warning findings appear in the report and telemetry and do not block.
  4. Findings carry stable machine identifiers and evidence keys.
  5. Checks are deterministic and read only the package and the target.
- **Forbidden:** source-system calls in a pattern; adding a failure class by changing the phase gate.
- **Checked by:** test:ImportPreparerTests.PrepareAsync_ReturnsChangesRequired_WhenBlockingFindingsExist
- **Source:** ADR-0010

### S-MOD-003: Package validation

Checks package invariants around phase transitions.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Infrastructure.Agent/Validation/PackageValidator.cs`
- **Consumers:** system:agent (JobAgentWorker)
- **Kind:** in-process interface
- **Surface:** `IPackageValidator`, `ValidationResult`, `ValidationError`, `PackageConfigNotFoundException`
- **Guarantees:**
  1. Validation reads the package through `IPackageAccess`.
  2. A failed validation is reported as a failed task and a terminal worker event on `POST /workers/{workerId}/events`.
- **Checked by:** review
- **Source:** ADR-0016, ADR-0020

### S-MOD-FT-001: Field transform tool

The run-wide tool that rewrites work-item fields during export or import.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/Tools/IFieldTransformTool.cs`
- **Consumers:** system:modules (WorkItems)
- **Kind:** in-process interface
- **Surface:** `IFieldTransformTool.ApplyTransforms`, `IsEnabledForPhase`, `IFieldTransform`, `IFieldTransformFactory`; options `MigrationPlatform:Tools:FieldTransform` (`FieldTransformOptions`, `FieldTransformGroupOptions`, `FieldTransformRuleOptions`)
- **Guarantees:**
  1. Groups and rules run in configured order, gated by `Enabled` and `ApplyTo`.
  2. A transform returns a new field dictionary and never mutates its input.
  3. `System.CreatedBy`, `System.ChangedBy` and `System.AuthorizedAs` are never transformed.
  4. Unknown transform types and invalid regex patterns fail at startup.
  5. Tags are de-duplicated after any change to `System.Tags`.
  6. Each run emits spans `fieldtransform.apply`, `fieldtransform.pipeline.execute`, `fieldtransform.group.execute` and metrics.
- **Checked by:** test:FieldTransformOptionsValidatorTests.Validate_ValidRuleWithValidPattern_Succeeds
- **Source:** ADR-0017

### S-MOD-ID-001: Identity translation

The resolution pipeline from source identity to target identity.

- **Owner:** system:modules, `src/DevOpsMigrationPlatform.Abstractions.Agent/Tools/IIdentityTranslationTool.cs`
- **Consumers:** system:modules (TeamsOrchestrator, RevisionFolderProcessor, WorkItemsModule, IdentitiesModule)
- **Kind:** in-process interface
- **Surface:** `IIdentityTranslationTool.Translate`, `IsEnabled`, `DefaultIdentity`; `IIdentitiesOrchestrator`; `IIdentityMatchingStrategy`; options `MigrationPlatform:Tools:IdentityTranslation`
- **Guarantees:**
  1. `Translate` is synchronous and reads only the Prepare cache.
  2. Order: mapping.json, UPN, display name (NFC, case-insensitive), then `DefaultIdentity` or pass-through.
  3. Ambiguous matches are unresolved, never resolved.
  4. `IIdentityMappingService` is consulted only by the orchestrator.
- **Checked by:** review
- **Source:** ADR-0017
- **See:** S-CNX-001
```

### docs/specs/modules/behaviour.md

```markdown
### B-MOD-001: Board config is skipped when the connector lacks it

When the connector does not declare BoardConfig, the board extension emits BoardConfigSkipped and writes nothing.

- **Proven by:** test:BoardConfigTeamExtensionTests.Export_WhenTfsConnector_CapabilityAbsent_SkipsExport
- **Seams:** S-CNX-002/G1
- **Rules:** R-CNX-001
```

### docs/specs/package/rules-workitems.md (for the PKG owner to merge)

```markdown
### R-PKG-WI-001: Work item revisions live in date and tick folders

Revisions are stored at `WorkItems/yyyy-MM-dd/<ticks>-<workItemId>-<revisionIndex>/revision.json`, where the date and ticks come from `changedDate` in UTC, and import reads them in lexicographic order.

- **Why:** the folder names are the ordered log, so no index is needed.
- **Applies to:** system:package
- **Checked by:** test:WorkItemOrchestratorFilterTests.ImportAsync_WithFilters_ProcessesRevisionsInDeterministicOrder
- **Source:** ADR-0001
- **Forbidden:** sorting enumerated revisions in memory; any other folder naming.

### R-PKG-WI-002: Attachments sit beside the revision that added them

Each attachment binary is stored in its revision folder and listed in `revision.json` with `originalName`, `relativePath`, `sha256` and `size`.

- **Why:** the revision folder is the unit of streaming and resume.
- **Applies to:** system:package
- **Checked by:** review
- **Source:** ADR-0001
- **Forbidden:** a global attachments or embedded-images folder.

### R-PKG-WI-003: revision.json carries the revision delta

`revision.json` holds `workItemId`, 0-based `revisionIndex`, `changedDate`, changed `fields`, the full `links` snapshot, added `attachments` and optional `embeddedImages`.

- **Why:** import replays each revision exactly once from its own file.
- **Applies to:** system:package
- **Checked by:** review
- **Source:** ADR-0001

### R-PKG-WI-004: Comments live in their own folders beside revisions

Each comment is stored at `WorkItems/yyyy-MM-dd/<ticks>-<workItemId>-c<commentId>/comment.json` with `workItemId`, `commentId`, `text`, `createdBy`, `createdDate` and, when edited, `modifiedBy` and `modifiedDate`.

- **Why:** comments then stream in the same order as revisions.
- **Applies to:** system:package
- **Checked by:** review
- **Source:** ADR-0001
- **Forbidden:** a flat `<workItemId>-comments.json` file.
```

### docs/specs/agent/rules.md (errors; for the AGT owner)

```markdown
### R-AGT-ERR-001: Blocking errors propagate to the orchestrator

Modules and connectors let a blocking exception propagate instead of catching it.

- **Why:** a swallowed error leaves a half-written target with no record.
- **Applies to:** system:modules, system:connectors
- **Checked by:** test:QueueCommandTests.Queue_Import_ADO_Fixture_FieldMissing_WritesErrorsJson
- **Source:** review
- **Forbidden:** catch-and-return or log-only handling of a blocking error; a module writing its own errors.json.

### R-AGT-ERR-002: JobPlanOrchestrator records task failures

`JobPlanOrchestrator` catches every non-cancellation task exception, writes `.migration/errors.json`, marks the task Failed and fails its dependants.

- **Why:** one writer avoids races and gives operators one place to look.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/Context/JobPlanOrchestrator.cs`
- **Checked by:** test:QueueCommandTests.Queue_Import_ADO_Fixture_FieldMissing_WritesErrorsJson
- **Source:** review
```

### docs/specs/platform/rules-configuration.md

```markdown
### R-PLT-CFG-001: Module and connector code reads options only through IOptions

Module and connector code binds configuration through `IOptions<T>`.

- **Why:** typed options are validated once at startup.
- **Applies to:** system:modules, system:connectors
- **Checked by:** review
- **Source:** ADR-0028
- **Forbidden:** `IConfiguration.GetValue` or indexer reads in module or connector code.

### R-PLT-CFG-002: Options classes are immutable

Options properties use `init` setters.

- **Why:** options must not change after validation.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions/Options/**`
- **Checked by:** backlog item (41 setters remain)
- **Source:** review

### R-PLT-CFG-003: The schema is generated from the options types

`migration.schema.json` is generated from the registered options sections by `DevOpsMigrationPlatform.SchemaGenerator`.

- **Why:** a hand-kept schema drifts from the code.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions/Options/**`, `src/DevOpsMigrationPlatform.SchemaGenerator/**`
- **Checked by:** build:SchemaGenerator
- **Source:** ADR-0028

### R-PLT-CFG-004: Behaviour differences come from configuration

Agent, module and connector code does not branch on the host environment name.

- **Why:** the same build must behave the same in every environment.
- **Applies to:** system:agent, system:modules, system:connectors
- **Checked by:** review
- **Source:** review

### R-PLT-CFG-005: Environment.Type selects the topology

`Environment.Type` is Standalone or Hosted.

- **Why:** the CLI starts a local stack only for Standalone.
- **Applies to:** system:cli
- **Checked by:** review
- **Source:** review

### R-PLT-CFG-006: Source and target types are registered connectors

`Source.Type` and `Target.Type` name a registered connector type.

- **Why:** an unknown type would fail late, after work has started.
- **Applies to:** system:platform
- **Checked by:** review
- **Source:** ADR-0013

### R-PLT-CFG-007: Authentication types

`Authentication.Type` is AccessToken or Windows, and Windows is used only with TeamFoundationServer.

- **Why:** each connector supports a known credential type.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions/Options/**`
- **Checked by:** review
- **Source:** ADR-0018

### R-PLT-CFG-008: Required options fail at startup

Missing or invalid required options fail validation at startup with a message naming the option.

- **Why:** failing late wastes a run and can leave partial output.
- **Applies to:** system:platform
- **Checked by:** test:ConfigVersionGateTests.Validate_ConfigVersion2_Passes
- **Source:** ADR-0028

### R-PLT-CFG-009: Only ConfigVersion 2.0 loads

A configuration whose `ConfigVersion` is not "2.0", or that has `Scope` or `Extensions` under a module, is rejected at load and at ValidateOnStart with a rewrite message.

- **Why:** a silent default would run a migration nobody configured.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure/Config/**`
- **Checked by:** test:ConfigVersionGateTests.Load_V1Config_FailsWithUpgradeInstructions
- **Source:** ADR-0028
- **Forbidden:** a legacy shim or dual-read path.

### R-PLT-CFG-010: Breaking configuration changes bump ConfigVersion

Renaming or removing an option bumps `ConfigVersion`, and the old version is rejected with an actionable rewrite message.

- **Why:** operators must know their file no longer means what it did.
- **Applies to:** system:platform
- **Checked by:** review
- **Source:** ADR-0028

### R-PLT-CFG-011: Module options have three aspects

Each module's options are `Selection`, `Data` and `Processing`, declared through `IModuleContract`.

- **Why:** one anatomy makes every module configurable the same way.
- **Applies to:** system:modules
- **Checked by:** test:ConfigVersionGateTests.Load_V2ConfigWithStrayLegacyKeys_NamesTheKeys
- **Source:** ADR-0028

### R-PLT-CFG-012: Secrets are referenced by environment variable

Credential and URL options accept `$ENV:VARNAME`, resolved at use.

- **Why:** secrets stay out of configuration files.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions/Options/**`
- **Checked by:** review
- **Source:** review
```

S-PLT-CFG-001 (top-level configuration shape) is left to the platform owner as a file-format seam listing `ConfigVersion, Mode, Package, Source, Target, Modules, Environment` (`MigrationPlatformOptions.cs:17`).

## 4. Merge clusters and open questions

### Merge clusters

| Cluster | Statements | Survivor |
|---|---|---|
| No stubs / three connectors | CR:7, CR:8, CR:28, CR:29, CM:7, CM:20-21, MR:83 | R-CON-010 + R-CNX-001 |
| Streaming | MR:26, MR:159-160, WR:102,104, IS:5, IS:44-45 | R-CON-004 |
| Folder layout / order | MR:24, MR:99-104, WR:9-21, IS:9-12 | R-PKG-WI-001 |
| Staged import | MR:110-120, WR:66-74, IS:16-27 | R-MOD-WI-001 |
| Idempotency | WR:80-83, IS:33-40 | R-MOD-WI-002 |
| Identity as a service | MR:71, MR:164, IM:5, IM:63, IM:78 | R-MOD-ID-003 |
| Failure patterns | MR:132-139, IFP:7-24 | S-MOD-002 |
| Package access | MR:61, MR:85, MR:89, VS:24 | R-PKG-003 / S-PKG-001 |
| ConfigVersion | CFG:25, CFG:30, CMod:25, CMod:44-51, CMod:62 | R-PLT-CFG-009/-010 |

### Open questions for Martin

1. **TFS gaps vs constitution 10.** TFS declares no capabilities (`TfsConnectorCapabilityProvider.cs:23`), uses a null board adapter and an empty identity adapter, and has no comment source, team target, embedded-image downloader or repo discovery. The TFS client libraries support team settings, iterations, members and capacity (TFS 2015+), comments, and identity lookup by account or display name. Do we build these (the code change), or record per-capability API exemptions in an ADR?
2. **Field transform failure behaviour** (Skip/Error/ResetValue, `FailureRule`) is in the contract but not in code. Build it or drop it? Also, what is the v2 config key for the WorkItems field-transform toggle, now that `Extensions` is removed?
3. **TFS auth.** Is Windows the only TFS auth (rule), or does the TFS agent also accept AccessToken (the code builds credentials from the endpoint)?
4. **ManagedIdentity** is required by configuration-rules but does not exist in `AuthenticationType`. Build it or drop it?
5. **Tier 0 rejection** of TFS with a non-`file:///` package: which test proves it? If there is none, should it be a backlog item?
6. **Comment order.** Should "comments sorted by createdDate" read "emitted in createdDate order from the source" (no in-memory sort)?
7. **init-only options.** 41 `set` accessors remain in `Abstractions/Options`. Convert them, or allow `set` where the binder needs it?
8. **`IsDevelopment()`** in `ControlPlaneHost/Program.cs:88`. Should hosts be exempt from the no-environment-branching rule?
9. **errors.json location.** The orchestrator writes `.migration/errors.json` (router), but the CLI tells users to look in `<package root>/errors.json` (`QueueCommand.cs:244`). Which is right? One of them is a bug.
10. **Attachment idempotency key and report paths.** Is the key `(workItemId, revisionIndex, relativePath)` or `(source_attachment_id, target_url)`? Does Identities write `Identities/prepare-report.json`, or does it write `.migration/prepare-report.json`? Also confirm the `ImportFailureFinding` field names.
11. **Unresolved identities.** IM:46 says they do not fail import, but IM:59 says they block it. Which is the standing decision?
