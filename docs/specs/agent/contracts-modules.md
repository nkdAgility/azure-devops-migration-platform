---
kind: contracts
system: agent
prefix: AGT
---

# Module contracts

### S-AGT-006: Module phase contract

The one in-process contract by which the agent drives a module, a pure capture handler or an analyser.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Modules/IModule.cs`
- **Consumers:** system:agent (`JobPlanOrchestrator`, `JobExecutionPlanBuilder`, `JobAgentWorker`)
- **Kind:** in-process interface
- **Surface:** `IModule : ICapture` (`Name`, `DependsOn`, `SupportsInventory`, `SupportsExport`, `SupportsPrepare`, `SupportsImport`, `SupportsValidate`, `Contract`, `CaptureAsync`, `ExportAsync`, `PrepareAsync`, `ImportAsync`, `ValidateAsync`, each phase returning `TaskExecutionResult`); `ICapture`; `IAnalyser`
- **Guarantees:**
  1. Every module carries all five phase methods in one type; a module whose `Supports*` flag is false gets no task for that phase.
  2. A pure `ICapture` takes part in inventory capture only.
  3. An `IAnalyser` runs after inventory capture and writes analysis artefacts to the package.
  4. `ValidateAsync` is a per-module pre-flight check of the module's package artefacts.
- **Forbidden:** a phase-specific module type; a compile-time guard that removes a phase method.
- **Checked by:** review
- **Source:** ADR-0012, ADR-0014, ADR-0017
- **See:** R-AGT-004, R-AGT-006

### S-AGT-007: Module orchestrators

The per-concern workflow contracts a module delegates to: module, then orchestrator, then extensions, then adapter, tool or package.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Modules/IWorkItemsOrchestrator.cs`
- **Consumers:** system:agent (modules)
- **Kind:** in-process interface
- **Surface:** `IWorkItemsOrchestrator`, `INodesOrchestrator`, `ITeamsOrchestrator`, `IIdentitiesOrchestrator`, `IDependencyOrchestrator`, `IInventoryOrchestrator`, `IWorkItemsNodeReadinessOrchestrator`, `IWorkItemExportOrchestrator`, `IWorkItemExportOrchestratorFactory`
- **Guarantees:**
  1. One orchestrator abstraction per concern carries every phase that concern supports.
  2. Orchestrators own the entity loop, checkpointing, progress and metrics.
- **Forbidden:** an orchestrator split by phase or direction.
- **Checked by:** `test:WorkItemsModuleArchitectureTests.WorkItemsModule_UsesSingleWorkItemsOrchestratorAbstraction`
- **Source:** ADR-0017, ADR-0030
- **See:** R-AGT-005

### S-AGT-008: Module extension

The single cross-cutting contract for one capability's export and import logic.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/IModuleExtension.cs`
- **Consumers:** system:agent (orchestrators)
- **Kind:** in-process interface
- **Surface:** `IModuleExtension` (`Module`, `Name`, `Order`, `SupportsExport`, `SupportsImport`, `IsEnabled`, `ExportAsync`, `ImportAsync`); `IExtensionContext` (`Organisation`, `ProjectName`, `EntityId`, `TargetEntityId`, `Package`)
- **Guarantees:**
  1. Extensions run in `Order` for the module named by `Module`.
  2. The host module's concrete context record implements `IExtensionContext`.
- **Forbidden:** an `I{Domain}Extension` sub-interface.
- **Checked by:** review
- **Source:** ADR-0017, ADR-0019
- **See:** R-AGT-010, R-AGT-011, R-AGT-012

### S-AGT-009: Tools

Run-wide singleton services that orchestrators and extensions consume through DI.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Tools/INodeTranslationTool.cs`
- **Consumers:** system:agent (orchestrators, extensions)
- **Kind:** in-process interface
- **Surface:** `INodeTranslationTool`, `IIdentityTranslationTool`, `IEmbeddedImageReferenceTool`, `IFieldTransformTool`
- **Guarantees:**
  1. One instance per run, configured once under `MigrationPlatform:Tools:{Tool}` and bound from the active job's config.
- **Forbidden:** a tool in a module's extension list.
- **Checked by:** `test:ToolTaxonomyArchitectureTests.WorkItemsModule_ContainsNoTypeNamedTool`, `test:FieldTransformToolLifetimeTests.FieldTransformTool_IsRegisteredAsSingleton`
- **Source:** ADR-0026
- **See:** R-AGT-018

### S-AGT-010: Module anatomy

The platform-owned description of a module's configuration aspects.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Modules/IModuleContract.cs`
- **Consumers:** system:platform (schema generation), system:cli
- **Kind:** in-process interface
- **Surface:** `IModule.Contract`, `IModuleContract` (`ModuleName`, `Selection`, `Data`, `Processing`), `ISelectionDefinition`, `IDataDefinition`, `IProcessingDefinition` (`Name`, `Required`)
- **Guarantees:**
  1. A module's config has exactly the aspects Selection, Data and Processing.
  2. A `Required` entry is intrinsic and has no enable switch.
- **Forbidden:** user-editable contract metadata; an `Extensions` aspect.
- **Checked by:** review
- **Source:** ADR-0028
- **See:** R-AGT-019

### S-AGT-011: Import failure patterns

Composable Prepare-time readiness checks for work item import.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/WorkItems/IImportFailurePattern.cs`
- **Consumers:** system:agent (WorkItems prepare), system:cli (readiness report)
- **Kind:** in-process interface
- **Surface:** `IImportFailurePattern`, `ImportFailurePatternContext`, `ImportFailureFinding`, `ImportFailureSeverity`, `WorkItemsPrepareReadinessResult`, `ImportReadinessReport`
- **Guarantees:**
  1. Prepare evaluates patterns in order; one pattern may emit many findings.
  2. Readiness is exactly `Ready` or `ChangesRequired`; any blocking finding gives `ChangesRequired`.
  3. Warning findings appear in the report and telemetry and do not block.
  4. Checks are deterministic and read only the package and the target.
- **Forbidden:** source-system calls in a pattern.
- **Checked by:** `test:ImportPreparerTests.PrepareAsync_ReturnsChangesRequired_WhenBlockingFindingsExist`, `test:NodePathValidatorTests.EvaluateAsync_ReturnsBlockingFindings_WhenDistinctPathsAreMissingOnTarget`
- **Source:** ADR-0010, ADR-0027

### S-AGT-012: Field transform tool

The run-wide tool that rewrites work item fields during export or import.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Tools/IFieldTransformTool.cs`
- **Consumers:** system:agent (WorkItems)
- **Kind:** in-process interface
- **Surface:** `IFieldTransformTool` (`ApplyTransforms`, `IsEnabledForPhase`), `IFieldTransform`, `IFieldTransformFactory`; options `MigrationPlatform:Tools:FieldTransform` (`FieldTransformOptions`, `FieldTransformGroupOptions`, `FieldTransformRuleOptions`)
- **Guarantees:**
  1. Groups and rules run in configured order, each fed the previous output, gated by `Enabled` and `ApplyTo`.
  2. A transform returns a new field dictionary and never mutates its input.
  3. `System.CreatedBy`, `System.ChangedBy` and `System.AuthorizedAs` are never transform targets.
  4. Unknown transform types and invalid regex patterns fail options validation at startup.
  5. Tags are de-duplicated after any change to `System.Tags`.
- **Checked by:** `test:FieldTransformOptionsValidatorTests.Validate_UnknownTransformType_Fails`, `test:FieldTransformPipelineTests.Execute_GroupsExecuteInOrder_OutputFeedsNextTransform`
- **Source:** ADR-0026
- **See:** R-AGT-036

### S-AGT-013: Identity translation

The run-wide tool that turns a source identity into a target identity.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Tools/IIdentityTranslationTool.cs`
- **Consumers:** system:agent (Teams, WorkItems and Identities orchestrators, revision replay)
- **Kind:** in-process interface
- **Surface:** `IIdentityTranslationTool` (`Translate`, `IsEnabled`, `DefaultIdentity`); `IIdentityMatchingStrategy`; options `MigrationPlatform:Tools:IdentityTranslation`
- **Guarantees:**
  1. `Translate` is synchronous and reads only the cache Prepare built.
  2. Order: operator override in `mapping.json`, then prepared match (UPN, then normalised display name), then `DefaultIdentity`, then the source value.
  3. An ambiguous match stays unresolved.
- **Checked by:** `test:IdentityTranslationToolPurityTests.Translate_ExplicitOverride_WinsOverPreparedAndDefault`, `test:IdentitiesOrchestratorPrepareTests.PrepareAsync_AmbiguousDisplayName_LeavesUnresolved`
- **Source:** ADR-0026
- **See:** R-AGT-021, R-AGT-035

### S-AGT-014: Identity mapping

The one service that resolves source identities against the prepared mapping for the identity orchestrator, prepare validation and revision replay.

- **Owner:** system:agent, `src/DevOpsMigrationPlatform.Abstractions.Agent/Identity/IIdentityMappingService.cs`
- **Consumers:** system:agent (`IdentitiesOrchestrator`, `IdentityMappingValidator`, revision replay)
- **Kind:** in-process interface
- **Surface:** `IIdentityMappingService`
- **Guarantees:**
  1. Every consumer in a run gets the same target for the same source identity.
- **Forbidden:** module-local identity matching engines.
- **Checked by:** `test:WorkItemResolutionProcessorTests.ProcessAsync_WhenIdentityFieldPresent_ResolvesViaIdentityMappingService`
- **Source:** ADR-0017
- **See:** R-AGT-021
