# Reconcile report: constitution, cross-system rules, lexicon, systems (ADMP #228)

Area: R-CON-*, R-ALL-*, lexicon, `docs/specs/systems.md`, non-package rows of `seams.md`.
Worktree HEAD read on 2026-12-02. All evidence below was read from the code, not inferred.
Package-owned statements (layout, cursors, IPackageAccess guarantees) are given verdict `merge` to the
package report's targets (named `R-PKG-*`/`S-PKG-*` placeholders, numbered by that report).

## 1. Coverage

| Source file | Statements | keep | correct | change code | drop | merge |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `.specify/memory/constitution.md` (sync reports, I–XI, stack, reject list, governance) | 96 | 9 | 14 | 6 | 31 | 36 |
| Constitution section of `CLAUDE.md` = `AGENTS.md` = `.agents/agents.md` = `.github/copilot-instructions.md` (four identical copies; byte-identical hash for the first two) | 16 | 6 | 2 | 2 | 6 | 0 |
| `.agents/20-guardrails/core/architecture-boundaries.md` | 33 | 4 | 5 | 1 | 7 | 16 |
| `.agents/20-guardrails/core/architecture-perspectives-ethos.md` | 26 | 0 | 0 | 0 | 20 | 6 |
| `.agents/20-guardrails/core/capability-ethos-rules.md` | 21 | 4 | 1 | 0 | 6 | 10 |
| `.agents/20-guardrails/core/coding-standards.md` | 38 | 7 | 3 | 2 | 6 | 20 |
| `.agents/20-guardrails/core/runtime-compatibility-net10-net481.md` | 22 | 3 | 0 | 0 | 8 | 11 |
| `.agents/20-guardrails/core/surface-usage.md` | 9 | 0 | 0 | 0 | 2 | 7 |
| `.agents/20-guardrails/core/taxonomy-naming.md` | 40 | 22 | 3 | 0 | 4 | 11 |
| `.agents/30-context/primers/terminology.md` | 44 | 26 | 6 | 0 | 2 | 10 |
| `.agents/30-context/primers/domain-model.md` | 17 | 4 | 3 | 0 | 2 | 8 |
| `.agents/30-context/primers/product-vision.md` | 16 | 9 | 1 | 0 | 0 | 6 |
| `.agents/30-context/domains/capability-seam-contract.md` | 6 | 0 | 0 | 0 | 1 | 5 |
| `.agents/30-context/domains/decision-records-summary.md` | 34 | 0 | 0 | 0 | 34 | 0 |
| `10-contracts/seam-catalog.yaml` (non-package rows) | 4 | 2 | 2 | 0 | 0 | 0 |
| `10-contracts/surface-catalog.yaml` (non-package rows) | 4 | 0 | 0 | 0 | 0 | 4 |
| **Total** | **426** | **96** | **40** | **11** | **129** | **150** |

`decision-records-summary.md` is dropped whole: it is a digest of `docs/adr/*` (history and status
text the format bans). Each live "current implication" is either already a rule below or belongs to
the system report that owns it (cited in section 2).

## 2. Statement table

Columns: source:line | statement | verdict | evidence | target. Work-item notes follow "WI:".

### 2a. Agent entry Constitution (CLAUDE.md/AGENTS.md/.agents/agents.md/copilot-instructions.md, lines 18–37)

| Src | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 7–14 | Mission: deterministic, resumable package; Source -> Files -> Target; pipeline Inventory->Validate | keep | product-vision agrees; `Job.Kind` phases | lexicon terms Package, Phase; README of root |
| 23 | 1. Source → Files → Target | keep | ADR-0001/0002; ControlPlane.csproj:16-17 has no connector reference | R-CON-001 |
| 24 | 2. Only agents write the package; CLI, TUI, CP, hosts read-only | correct | `IArtefactStore`/`IStateStore` are `internal` (Abstractions.Storage/IArtefactStore.cs:28, IStateStore.cs:12); writes go through `IPackageAccess` (IPackageAccess.cs:15). "hosts" is wrong: agent hosts MigrationAgent/TfsMigrationAgent do write | R-CON-002 |
| 25 | 3. CP coordinates, never executes, never caches package data | keep | ControlPlane.csproj:16-17 references only Abstractions + Abstractions.ControlPlane | R-CON-003 |
| 26 | 4. Stream, never materialize | keep | ADR-0001; coding-standards:64 | R-CON-004 |
| 27 | 5. Everything resumes, cursor-based | keep | PackagePathRouter.cs:37 cursor files; ADR-0003/0010 | R-CON-005 |
| 28 | 6. One canonical seam per concern | keep | ADR-0017; survivor of 5-file cluster M1 | R-CON-006 |
| 29a | 7. Failing test first, RED→GREEN→REFACTOR | keep | ADR-0017 | R-CON-007 |
| 29b | 7. Completion claims need fresh full-suite evidence | drop | process rule, speckit done checks (ADR-0033 evidence) | workflow.json |
| 30 | 8. Touch = Tag; DSL tests; Reqnroll retired | correct | `TestCategoryTaxonomyArchitectureTests.EveryTestMethod_CarriesParentFamilyAndSpecificCategory` checks every test, not only touched ones; no Reqnroll in Directory.Packages.props | R-CON-008 |
| 31 | 9. All agent telemetry via `POST /workers/{workerId}/events`; per-signal endpoints gone | change the code | WorkerEventsController.cs:63 exists, but ProgressController.cs:42 `POST /agents/lease/{leaseId}/heartbeat` (called from AgentWorkerBase.cs:229), ProgressController.cs:57 `GET /jobs/{jobId}/progress`, DiagnosticsController.cs:39, TelemetryController.cs:60 `/snapshot` remain. WI: remove or rule each (see Q2) | R-CON-009 |
| 32 | 10. Three connectors fully implemented; net481 not guarded away | change the code | 64 `#if !NET481` blocks across 26 files in `src/` (rg count); ADR-0018 records the gap. WI: one item per guarded feature | R-CON-010 |
| 33 | 11. Never commit/push unless asked | drop | process; speckit consent + Martin's global rules; ADR-0034 already relaxes it | workflow.json |
| 34 | 12. When unsure, stop and ask | drop | process | workflow.json |
| 36–37 | Directory-local AGENTS.md files add rules | correct | only `tests/AGENTS.md` exists; `src/AGENTS.md` does not | entry-file template (Q3) |
| 41–65 | Routing catalog, authority order, guardrails win | drop | replaced by `spec-find` and `docs/specs/` authority (proposal §2) | — |

### 2b. `.specify/memory/constitution.md`

| Src | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 1–174 | Five Sync Impact Reports | drop | history; banned by format | — |
| 182–184 | I. Source → Files → Target in all modes | merge | dup of entry rule 1 | R-CON-001 |
| 186–187 | Export/Import go "via `IArtefactStore`" | correct→merge | `IArtefactStore` is internal (IArtefactStore.cs:28); runtime uses `IPackageAccess` (79 files) | R-PKG (S-PKG-001) |
| 188–189 | No target APIs in export, no source APIs in import | merge | | R-CON-001 |
| 190 | Package is single source of truth and audit trail | merge | | lexicon "Package" |
| 194–202 | II. Streaming import; lazy `EnumerateAsync`; no in-memory sort; lexicographic stores | merge | `FileSystemArtefactStore`/`AzureBlobArtefactStore` names: check in package report | R-CON-004, R-PKG |
| 206–216 | III. WorkItems layout, date/revision folder names, attachments beside revision, lexicographic order | merge | WorkItemRevisionFolderParser.cs:15 | R-PKG (layout) |
| 220–231 | IV. Cursor file `Checkpoints/<modulename>.cursor.json`; stage values; idmap.db | correct→merge | real path is `{scope}/{action}.{module}.cursor.json` (PackagePathRouter.cs:37); idmap.db at PackagePathRouter.cs:20 | R-PKG (cursors) |
| 235–236 | V. Modules use only `IArtefactStore`/`IStateStore` | correct→merge | both internal; `IPackageAccess` is the surface | R-PKG / S-PKG-001 |
| 238–239 | No concrete store in module code | merge | `StorageBoundaryArchitectureTests.JobWorkers_DoNotUseStorageFileSystemNamespace` | R-PKG |
| 240–241 | Identity via `IIdentityMappingService`, no per-module resolution | keep | Abstractions.Agent/Identity/IIdentityMappingService.cs:10 | S-ALL-002 (seams.md) |
| 242–243 | IdentitiesModule first; order by operator config | merge | | R-MOD (modules report) |
| 244 | Local↔cloud storage switch needs zero module changes | merge | ADR-0022 | R-PKG |
| 248–249 | VI. CP, Job Engine, TUI, TFS subprocess isolated layers | correct | "Job Engine" and "TFS exporter subprocess" are not current terms; agents are hosts (TfsMigrationAgent.csproj:4) | R-CON-003, R-ALL-004 |
| 251–253 | CP must not execute, call APIs, touch package, unwrap secrets | merge | | R-CON-003 |
| 254–257 | Job Engine gets `MigrationJob`+`IProgressSink`, headless, no Console | correct→merge | `MigrationJob` replaced by `Job` (ADR-0009); no `Console.` in Infrastructure.Agent (rg empty) | R-AGT (agent report) |
| 258–261 | CLI builds `MigrationJob`, submits via `ControlPlaneClient`, no migration logic | correct | `Job` not `MigrationJob`; ControlPlaneClient.cs:26,69 `POST /jobs` | R-ALL-004 |
| 262–264 | TUI pure viewer | keep | | R-ALL-004 |
| 265–271 | TFS OM in .NET 4.8 subprocess spawned by CLI via `ExternalToolRunner`/`TfsExporterProcessAdapter` | drop | overtaken: `TfsMigrationAgent` polling agent (architecture-boundaries 19); `ExternalToolRunner`, `TfsExporterProcessAdapter` do not exist (rg: 0 definitions) | — |
| 268–270 | No .NET 10 project references the net481 project | keep | TfsMigrationAgent referenced by none (rg ProjectReference) | R-ALL-005 |
| 275–277 | VII. Deterministic export, retry-safe import | merge | | R-CON-005 |
| 278–280 | Breaking config/schema change needs version + upgrader | keep | ADR-0028 (ConfigVersion 2.0 rejects v1) | R-ALL-010 |
| 281–282 | `manifest.json` fields | merge | | R-PKG |
| 283–285 | Import idempotency via idmap + cursor; crashed agent replaced | merge | | R-CON-005 |
| 289–291 | IX. SOLID + constructor DI + `IOptions<T>` | keep | | R-ALL-006, R-ALL-007 |
| 293–296 | No service locator, statics, `new` of registered services | merge | | R-ALL-006 |
| 297–300 | No raw `IConfiguration`/env reads in services | merge | | R-ALL-007 |
| 301–304 | Options sealed, init, `SectionName`, validation attributes | merge | architecture-boundaries 27; ADR-0028 | R-ALL-007 |
| 305–308 | One `Add*Services` extension per group | keep | e.g. MigrationAgentServiceExtensions.cs | R-ALL-006 |
| 309–311 | Interfaces in `DevOpsMigrationPlatform.Abstractions` | correct | contracts are spread over four Abstractions* projects (e.g. IWorkerEventSink in Abstractions.Agent) | R-ALL-003 |
| 312–314 | SRP split of orchestration/IO/rules | drop | advice, not checkable; guide | — |
| 318–347 | VIII. SpecKit outer loop + 4-step inner loop with agents | drop | process; speckit owns it | workflow.json |
| 351 | No production code before failing test | merge | | R-CON-007 |
| 352–354 | One scenario/session/commit; phases not reordered | drop | process | workflow.json |
| 355–357 | DSL tests only, no Gherkin, Reqnroll retired | merge | | R-CON-008 |
| 358–359 | MSTest + Moq Strict; no xUnit/NUnit/Reqnroll | change the code | MSTest only in Directory.Packages.props; but 73 test files create loose/default `Mock<T>()` vs 91 with Strict. WI: either enforce Strict or correct the rule (Q5) | R-ALL-008 |
| 360–370 | Dual tags, families, SystemTest_Smoke operator-only | keep | `TestCategoryTaxonomyArchitectureTests.AllTestCategoryStrings_AreCanonical` | R-CON-008 (+ tests system rules) |
| 336–340, 485–486 | DSL lives in `tests/DevOpsMigrationPlatform.Testing` | correct | project is `tests/DevOpsMigrationPlatform.Testing.Dsl` | R-CON-008 |
| 371–374 | Category by intent; push tests down | drop | advice/guide | testing guide |
| 378–381 | X. 21 engineering categories in coding-standards | drop | coding-standards.md has no 21-category list (it has 8 sections) | — |
| 383–437 | Categories 1–21 (one statement each) | drop ×14, merge ×7 | aspirations without checks; merged: 4→R-ALL-006, 8→R-ALL-009, 10→R-ALL-007, 13→R-CON-005, 15→R-ALL-011/012, 17→R-ALL-013/014, 18→R-CON-004 | — |
| 414–415 | `dotnet list package --vulnerable` in every CI; HIGH/CRITICAL block | change the code | no `vulnerable` in `.github/` or build.ps1 (rg empty). WI: add scan job | R-ALL-012 |
| 419–420 | Pinned via Directory.Packages.props, no floating ranges | keep | no `Version="*"` in Directory.Packages.props | R-ALL-013 |
| 420–422 | Clean build + `dotnet test` before complete | drop | process; done checks | workflow.json |
| 423–428 | SPDX header, SA1633 error | keep | .editorconfig:15 `dotnet_diagnostic.SA1633.severity = error` | R-ALL-014 |
| 441–454 | XI. Full connector coverage, specs/plans for 3 connectors, TFS graceful skip | correct→merge | "graceful skip" contradicts entry rule 10 and runtime-compat rule 2; spec/plan clauses are process | R-CON-010 |
| 455–457 | Duplicate category 21 under XI | drop | copy-paste error | — |
| 466 | C# targeting .NET 9/10 | correct | all net10.0 or net481;net10.0 (csproj TargetFramework lines) | R-ALL-005 |
| 467–469 | net481 only in `CLI.TfsExport` | correct | project does not exist; net481-only: TfsMigrationAgent.csproj:4, Infrastructure.TfsObjectModel.csproj:4; multi-target: Abstractions*, Infrastructure, Infrastructure.Agent, Storage.* | R-ALL-005 |
| 470–472 | Abstractions multi-targeted, only records/DTOs/interfaces | keep | Abstractions.csproj:4 | R-ALL-003 |
| 473–474 | Spectre.Console.Cli only | keep | CLI.Migration.csproj:22 | R-CLI (cli report) |
| 475–481 | DI/Options stack | merge | | R-ALL-006/007 |
| 482–483 | Terminal.Gui for TUI | keep | CLI.Migration.csproj:23 | R-CLI |
| 491–493 | CP store PostgreSQL via EF Core, no in-memory | change the code (or drop) | AppHost/Program.cs:50,73 provision Postgres, but no `DbContext`/Npgsql in src (rg empty); CP uses `JobProgressStore` in memory. See Q4 | R-CP (control-plane report) |
| 494–495 | All services call `AddServiceDefaults()` | correct | ControlPlaneHost/Program.cs and MigrationAgent/Program.cs do; TfsMigrationAgent and CLI do not (net481 cannot) | R-ALL-015 |
| 496–498 | Aspire AppHost, two CI subprofiles | merge | | R-PLT (platform report) |
| 502–574 | Reject conditions (42 lines) | merge ×22, drop ×18, change ×2 | each repeats a principle above; process ones (launch.json, build.ps1, discrepancies.md, pending-actions.md, doc-task, compliance loop, rules under /docs) are speckit workflow. Change: 540 `.Result`/`.Wait()` (JobStreamController.cs:119,150 use `.Result`, after await, WI: confirm completed-task pattern or replace); 414 vuln scan | various |
| 540 | No `.Result`/`.Wait()` in production | change the code | JobStreamController.cs:119,150 | R-ALL-009 |
| 541 | Forward every `CancellationToken` | keep | review | R-ALL-009 |
| 542 | No secrets in source | keep | .github/workflows/governance.yml runs gitleaks | R-ALL-011 |
| 543–544 | SDK calls only behind abstractions | merge | | R-ALL-002 |
| 568 | CLI feature needs SystemTest | merge | | R-CLI |
| 578–620 | Governance: authority order, mandatory full loading, compliance loop, spec-completion gate, amendment semver | drop | replaced by speckit (spec-find, done checks, approval fingerprint) | workflow.json |

### 2c. `architecture-boundaries.md`

| Src | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 5–7 | Guardrail Challenge Protocol | drop | process | workflow.json |
| 13, 15, 17, 21, 39 | Rules 1,2,3,5,14 (layout, streaming, sort, attachments, lexicographic) | merge | | R-CON-004, R-PKG |
| 19 | Rule 4 cursors under `/{org}/{project}/.migration/` | merge | PackagePathRouter.cs:37 | R-PKG |
| 23 | Rule 6 Source→Package→Target | merge | | R-CON-001 |
| 25 | Rule 7 modules use `IPackageAccess` | merge | | S-PKG-001 |
| 27 | Rule 8 identity cross-cutting | merge | | S-ALL-002 |
| 29 | Rule 9 versioning + upgrader | merge | | R-ALL-010 |
| 31 | Rule 10 phase gates | merge | | R-AGT |
| 33 | Rule 11 CP no execution | merge | | R-CON-003 |
| 35 | Rule 12 agents stateless, package-backed state | merge | | R-PKG |
| 37 | Rule 13 `IArtefactStore` only file abstraction | correct→merge | internal type; known drift | S-PKG-001 |
| 41 | Rule 15 `Job` unit of exchange; kinds list | correct | ADR-0009 lists `Dependencies`; check `JobKind` enum in agent report | R-ALL-004 |
| 43 | Rule 16 CLI no migration logic | merge | | R-ALL-004 |
| 45, 47 | Rules 17–18 Job Engine headless, no Console | merge | | R-AGT |
| 49 | Rule 19 TfsMigrationAgent net481 polling agent | keep | TfsMigrationAgent.csproj:4; AgentLifecycleService.cs:41 | R-ALL-005 |
| 51 | Rule 20 path always CLI → CPHost → Agent | keep | ControlPlaneClient.cs:69; LocalStackHost.cs:27 | R-ALL-004 |
| 53–59 | Rule 20a reference topology | change the code + correct | CLI.Migration.csproj:28 references `Abstractions.Agent` and :30 `Infrastructure.Simulated` (forbidden by 20a and ADR-0007). ControlPlaneHost.csproj:9-11 references `Infrastructure.ControlPlane`, not `Abstractions`/`Infrastructure`. MigrationAgent.csproj:29-31 also references Storage.FileSystem, AzureDevOps, Simulated (allowed as composition root, ADR-0022). No test pins topology except storage. WI: remove CLI refs or rule them; add topology test | R-ALL-001 |
| 61 | Rule 21 mandatory reuse; new abstraction rules | correct | names `IArtefactStore.EnumerateAsync`, `WriteBinaryAsync` are internal; "used by ≥2 modules" unverifiable | R-ALL-003 |
| 63 | Rule 22 no workarounds without approval; record in discrepancies.md | drop | process | workflow.json |
| 65 | Rule 23 only agents write | merge | | R-CON-002 |
| 67 | Rule 24 identifiers from class stem | merge | | R-MOD |
| 69 | Rule 25 observability mandatory | merge | | R-AGT / observability |
| 71 | Rule 26 capture registration fails fast | merge | | R-AGT |
| 73 | Rule 27 `IOptions<T>` only; `AddSchemaEntry<T>` | merge | | R-ALL-007 |
| 75 | Rule 28 seams canonical and singular | merge | cluster M1 | R-CON-006 |
| 77 | Rule 29 guards compatibility-only | keep | ADR-0018 | R-ALL-016 |
| 79 | Rule 30 touched classes remediated first | drop | process (Q6) | workflow.json |
| 85 | Reference/defaults | drop | pointer | — |
| 1–3, 11 | Header, "23 rules" count elsewhere | drop | count is 30 + 20a; counts don't go in spec | — |

### 2d. `architecture-perspectives-ethos.md`

All six perspectives' "Evidence required" and "How to use" (lines 18–28, 41–44, 60–63, 79–82, 98–101, 117–119, 135–141, 148–150) are drop: process evidence, owned by the `nkda-engineering-practice` architecture-review skills. Invariants that are real rules merge: 37–39 → R-ALL-001/003; 55–58 → R-ALL-002; 74–77 → R-ALL-002; 113–115 → R-ALL-017; 128–133 deepening → drop (process).

### 2e. `capability-ethos-rules.md`, `surface-usage.md`, `capability-seam-contract.md` (cluster M1)

| Src | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| ethos 22–29 (rules 1–5, 8) | one seam, one surface, central engine, thin adapters, no duplicate policy, evolve behind seam | merge | | R-CON-006 |
| ethos 27 (rule 6) | names scream: `XxxTool` seam, `Xxx...Policy` adapter | correct | `*Tool` is pure engine per ADR-0026; seam owners also include `*Service` (IIdentityMappingService) and `*Orchestrator` | R-ALL-017 |
| ethos 28 (rule 7) | seam interfaces in Abstractions/Abstractions.Agent | keep | AbstractionsPortArchitectureTests | R-ALL-003 |
| ethos 30, 42–52 | Capability Seam Decision block in spec/plan before code | keep | ADR-0017 (design evidence; check is skill) | R-ALL-018 |
| ethos 34–40 | reject list | merge | | R-CON-006 |
| ethos 56–70 | Extension seam ethos: three conditions | keep | ADR-0019; `IModuleExtension.cs:34` | R-ALL-019 |
| ethos 72–82 | Exception protocol | drop | process | — |
| surface 7–10, 15–19 | one surface, no parallel entrypoints | merge | | R-CON-006 |
| surface 11, 20 | Class C change governance | drop | process (change-classes.yaml) | workflow.json |
| seam-contract 8–43 | summary of the above | merge | | R-CON-006, R-ALL-018/019 |

### 2f. `coding-standards.md`

| Src | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 18 | deterministic, testable; drift is reject | drop | vague | — |
| 20–25 | touched-scope remediation, refactor first | drop | process (Q6) | workflow.json |
| 29–31 | modern .NET; net481 only in TfsMigrationAgent + Infrastructure.TfsObjectModel | correct | multi-targeted libraries also build net481 | R-ALL-005 |
| 32 | shared runtime rules | merge | | R-ALL-016 |
| 33 | credentials via job payload, never CLI args | keep | ADR-0008 | R-ALL-011 |
| 37–40 | Spectre CLI, Terminal.Gui TUI, TUI no Console | merge | | R-CLI |
| 39 | execution logic stays in agents | merge | | R-CON-003, R-ALL-004 |
| 44 | constructor DI, no locator | merge | | R-ALL-006 |
| 45 | no static mutable state | keep | review | R-ALL-006 |
| 46–49 | no raw file I/O in modules; one seam; thin adapters | merge | | S-PKG-001, R-CON-006 |
| 53–57 | SOLID interpretation | drop | guide | — |
| 61 | deterministic naming | merge | | R-PKG |
| 62–63 | async end-to-end, no `.Result`, propagate token | merge | | R-ALL-009 |
| 64 | stream unbounded data | merge | | R-CON-004 |
| 68–70 | domain types, contracts in Abstractions*, immutable DTOs | keep (70), merge (69) | | R-ALL-020, R-ALL-003 |
| 71 | `AzureDevOps`, never `ADO` in type names | change the code | `AdoBoundaryIsolationTests`, `AdoPackageBoundaryIntegrationTests` (test types). WI: rename, or scope rule to `src/` | R-ALL-021 |
| 75 | do not swallow exceptions | keep | review | R-ALL-022 |
| 76–79 | guards compatibility-only; validation surfaces; remove when touched | merge | | R-ALL-016 |
| 80 | structured logging | merge | | R-AGT observability |
| 84–89 | prohibited patterns | merge | 89: `NotImplementedException` in src: 0 files (rg) | R-CON-001/004/010, R-ALL-002 |

### 2g. `runtime-compatibility-net10-net481.md`

Rules 1, 2, 6 (lines 21–22, 26) merge → R-ALL-016 and R-CON-010. Rules 3, 4 (23–24) keep → R-ALL-016. Rule 7 "shared contracts tested on both frameworks" (27) keep → R-ALL-023 (check: `Net481GuardedTypesContractTests.Type_IsAvailable_ForNet481Build` covers type availability only; WI to extend). Rules 5, 8, 9, 10 and Implementation Hierarchy/Decision Model (25, 28–30, 44–87) are design advice → drop (move to a net481 guide). Review questions and evidence (32–78) drop (process). Reject list (57–65) merge. Intent "all features fully supported on net481" (16, 91–95) merge → R-CON-010.

### 2h. Lexicon sources (`taxonomy-naming.md`, `terminology.md`, `domain-model.md`, `product-vision.md`)

| Src | Term | Verdict | Evidence | Lexicon entry |
| --- | --- | --- | --- | --- |
| tax 7–9, term 42, dm 66–68 | Agent | keep (merge 3) | AgentWorkerBase.cs | Agent |
| tax 11–13, term 26, dm 17–19 | Module | correct | dm 19 "only extension point" is wrong: `IModuleExtension`, `ICapture`, `IAnalyser` also exist | Module |
| tax 15–17 | Orchestrator | keep | IWorkItemsOrchestrator | Orchestrator |
| tax 19–29 | Processor, Lifecycle, Resolver, Strategy | keep | ADR-0029 renames | same |
| tax 31–33 | Adapter | keep | | Adapter |
| tax 35–38 | Source (connector seam) | keep, conflicts with term 30 "Source = system migrated from" | both used | Source system / Source (seam), Q7 |
| tax 40–42 | Registry | keep | | Registry |
| tax 44–47 vs term 28 vs dm 27 | Tool: pure/stateless (tax, ADR-0026) vs "may perform I/O" (term, dm) | correct | ADR-0026 + `ToolTaxonomyArchitectureTests.WorkItemsModule_ContainsNoTypeNamedTool` side with pure | Tool |
| tax 49–52 | Service | keep | AttachmentReplayService | Service |
| tax 54–93 | Factory, Store, Provider, Client, Sink, Builder, Accessor, Validator | keep; Store example correct | Store example names internal `IArtefactStore` | same |
| tax 95–97, term 24, dm 5–7, pv 15 | Package | merge | | Package |
| tax 99–113 | Capability, Contract, Seam, Worker | keep | | same |
| tax 117 | Runtime chain Module→Orchestrator→Extension→Adapter/Tool→PackageAccess | keep (architecture prose) | | agent architecture.md |
| tax 119–134 | Term distinctions | keep as `Not:`/definitions | | per term |
| tax 136–140 | Naming forms `I<Domain><Role>` | keep | | R-ALL-017 |
| tax 144–154 | Operator (two scopes) | keep | | Operator |
| tax 156–161 | Maintainer (names a person) | correct | drop personal name; point to `.agents/OWNERS`/CODEOWNERS | Maintainer |
| term 9–16, dm 13–15 | Phases + Migrate | keep | | Inventory…Validate, Migrate |
| term 25 | Artefact | keep | | Artefact |
| term 27, dm 21–23 | Analyser; dm says declares `DependsOn` | correct | ADR-0027: ordering via `DependencyPhase.Analyse` | Analyser |
| term 29, dm 31–32 | Connector, 3 variants | keep | | Connector |
| term 30–31, dm 34–36 | Source / Target systems | keep | | Source system, Target system |
| term 39, dm 9–11 | Job lifecycle; dm has `Mode`/`Config` | correct | `Job.Kind`, `ConfigPayload` (ADR-0009, rule 15) | Job |
| term 40 | Job Task | keep | | Job Task |
| term 41, dm 62–64 | Control Plane | keep | | Control Plane |
| term 43 | TFS Export Agent | correct | name is TFS Migration Agent (`TfsMigrationAgent`), a polling agent, not a subprocess | TFS Migration Agent; Not: TFS Export Agent |
| term 44–46 | Lease, Heartbeat, Entitlement | keep (Heartbeat pending Q2) | ProgressController.cs:42 | same |
| term 54–58, dm 46–52 | Checkpoint, Cursor, IdMap, Provenance Marker, Revision watermark | keep / merge | dm 48 path `.migration/Checkpoints/` vs project-scoped (PackagePathRouter.cs:37): package report | same |
| term 66–71 | Work item pattern terms | merge | | modules lexicon (MOD) |
| term 79 | Three-Channel Model = SSE/polled/snapshot | correct | ADR-0006: O-1 OTel, O-2 progress, O-3 logs; wire per ADR-0020 | Telemetry channel |
| term 80–88 | Progress Event…Platform Metrics | keep (81 "always injected as optional" → review in agent report) | | same |
| term 96–99 | Terms to avoid | keep as `Not:` | | Migrate, Package, Cursor |
| dm 38–44 | Artefact Store / State Store as module-facing | correct | both internal; module term is Package Access | Package Access; Not: artefact store (as API) |
| pv 3–26 | What it is / is not | keep | | root README Is/Does |
| pv 28–34 | Deployment modes Standalone/Self-hosted/Hosted | keep | LocalStackHost.cs:27 (Standalone) | Deployment mode |
| pv 36–46 | Sources and targets | correct | "Azure DevOps Server (formerly TFS)" and "TFS legacy" overlap; state by connector | connectors README |

### 2i. Seam/surface catalog rows (non-package) for `seams.md`

| Src | Row | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| seam 10–15, surf 17–27 | node_translation → `INodeTranslationTool` | keep | Abstractions.Agent/Tools/INodeTranslationTool.cs:10 | S-MOD-? row (owner modules) |
| seam 16–21, surf 28–36 | identity → `IIdentityMappingService` | keep | IIdentityMappingService.cs:10 | S-ALL-002 (no single owner) |
| seam 22–28, surf 37–47 | field_transform → `IFieldTransformTool` | correct | contract_doc moves into contracts.md; surface owner `Tools.FieldTransform` is config path, not type | S-MOD-? |
| seam 29–37, surf 48–62 | orchestration → "I*Orchestrator abstractions" | correct | a wildcard is not an owner file; list concrete interfaces (e.g. `IJobPlanOrchestrator`, `IWorkItemsOrchestrator`); contracts-index lacks orchestrator contract (known drift) | S-AGT-? |
| missing | worker-event channel (ADR-0020) | add | WorkerEventsController.cs:63; IWorkerEventSink.cs:14 | S-ALL-001 (spans AGT/CP) |

## 3. Proposed entries

### `.specify/memory/constitution.md` (replaces whole file)

```markdown
---
kind: constitution
system: all
prefix: CON
---

### R-CON-001: Source and target meet only through the package

Export writes the package and import reads it; no code path carries data from a source system to a target system directly.

- **Why:** the package is the auditable, resumable source of truth.
- **Applies to:** system:agent, system:connectors, system:modules
- **Checked by:** review (WI: architecture test that export code never resolves a target connector and import never a source)
- **Source:** ADR-0001, ADR-0002
- **See:** S-PKG-001

### R-CON-002: Only migration agents write the package

The Migration Agent and the TFS Migration Agent are the only processes that write package content; the CLI, TUI, control plane and control-plane host read it at most.

- **Why:** one writer keeps the package consistent and resumable.
- **Applies to:** system:cli, system:control-plane, system:agent
- **Checked by:** review (WI: reference test that CLI and control-plane projects reach no `IPackageAccess` write member)
- **Source:** ADR-0005, ADR-0008
- **See:** R-ALL-001

### R-CON-003: The control plane coordinates and never executes

The control plane admits, stores, leases and reports jobs; it calls no source or target API, runs no module, reads or writes no package data and unwraps no secret.

- **Why:** execution lives in agents so the control plane stays stateless toward migrations.
- **Applies to:** system:control-plane
- **Checked by:** build:`src/DevOpsMigrationPlatform.ControlPlane/DevOpsMigrationPlatform.ControlPlane.csproj` references only Abstractions and Abstractions.ControlPlane
- **Source:** ADR-0004
- **Forbidden:** a project reference from control-plane projects to any connector, agent or storage project.

### R-CON-004: Unbounded data is streamed

Revisions, work items and package enumerations are processed one item at a time from `IAsyncEnumerable<T>` in enumeration order.

- **Why:** package size is unbounded and memory is not.
- **Applies to:** system:agent, system:modules, system:connectors, system:package
- **Checked by:** review
- **Source:** ADR-0001, ADR-0003
- **Forbidden:** materialising all revisions or work items; sorting an enumeration in memory.

### R-CON-005: Every step resumes from package state

Progress is recorded as cursors and plan state in the package, so re-running any phase skips completed work and is safe to retry.

- **Why:** a crashed agent is replaced and continues without data loss.
- **Applies to:** system:agent, system:modules, system:package
- **Checked by:** review (WI: name the resume test per phase in behaviour.md)
- **Source:** ADR-0003, ADR-0010
- **See:** R-PKG cursor rules

### R-CON-006: One canonical seam per concern

Each concern has one runtime seam with one public surface and one engine behind it; modules, orchestrators and extensions consume that seam through thin policy adapters.

- **Why:** a second entry point forks behaviour and defeats resume and review.
- **Applies to:** system:agent, system:modules, system:connectors, system:package
- **Checked by:** `test:WorkItemsModuleArchitectureTests.WorkItemsModule_UsesSingleWorkItemsOrchestratorAbstraction`; review for other concerns
- **Source:** ADR-0017
- **See:** seams.md
- **Forbidden:** a parallel runtime entry point or a duplicated concern engine in an adapter, extension or orchestrator.

### R-CON-007: Behaviour changes start from a failing test

Every behaviour change is driven by a test that fails before the production change and passes after it.

- **Why:** the test proves the change and guards it afterwards.
- **Applies to:** `src/**`
- **Checked by:** skill:nkda-engineering-practice:start-tests-first-session
- **Source:** ADR-0017

### R-CON-008: Every test carries its family and category tags

Every MSTest method carries a parent family tag (`CodeTest` or `SystemTest`) and one canonical specific category; behavioural tests are code-first MSTest on `DevOpsMigrationPlatform.Testing.Dsl`.

- **Why:** tags select the CI tiers and keep tests at the fastest level.
- **Applies to:** `tests/**`
- **Checked by:** `test:TestCategoryTaxonomyArchitectureTests.EveryTestMethod_CarriesParentFamilyAndSpecificCategory`, `test:TestCategoryTaxonomyArchitectureTests.AllTestCategoryStrings_AreCanonical`
- **Source:** constitution 2.0.1
- **Forbidden:** Reqnroll, Gherkin `.feature` files, xUnit, NUnit; an agent assigning `SystemTest_Smoke`.

### R-CON-009: Agent telemetry uses the unified worker-event channel

Agents send progress, diagnostics, metrics, task lists, heartbeats and terminal signals only as `WorkerEventBatch`es to `POST /workers/{workerId}/events` through `IWorkerEventSink`.

- **Why:** one sequenced, replayable channel serves every client.
- **Applies to:** system:agent, system:control-plane
- **Checked by:** `test:AbstractionsPortArchitectureTests.Workers_DoNotInjectConcreteUnifiedWorkerEventWriter` (WI: endpoint inventory test on control-plane routes)
- **Source:** ADR-0020
- **See:** S-ALL-001
- **Forbidden:** per-signal agent endpoints such as `POST /agents/lease/{leaseId}/heartbeat`.

### R-CON-010: Every connector implements every capability

Each source- or target-facing feature works on the Simulated, AzureDevOpsServices and TeamFoundationServer connectors, and on net481 the feature runs rather than being skipped.

- **Why:** an unimplemented connector is a silent data loss in a migration.
- **Applies to:** system:connectors, system:modules, system:agent
- **Checked by:** review (WI: test that fails on `#if !NET481` that removes behaviour; ratchet from 64 today)
- **Source:** ADR-0013, ADR-0018, ADR-0024
- **Forbidden:** `NotImplementedException`, placeholder returns, or a guard that degrades a feature on any connector or runtime.
```

Root agent entry files (CLAUDE.md, AGENTS.md, .agents/agents.md, copilot-instructions.md) keep only:
`R-CON-001 … R-CON-010` titles, a pointer to `.specify/memory/constitution.md`, "run spec-find -Path before
editing", "cite rule IDs in the completion report". Rules 11 and 12 go to the speckit entry template (Q1).

### `docs/specs/rules.md` (cross-system, `prefix: ALL`)

```markdown
---
kind: rules
system: all
prefix: ALL
---

### R-ALL-001: Project references follow the layer topology

The CLI references only Abstractions, Infrastructure and ServiceDefaults; the control-plane host references only control-plane projects and ServiceDefaults; agent hosts add Abstractions.Agent, Infrastructure.Agent and the connector and storage projects they compose.

- **Why:** the compiler is the cheapest boundary check.
- **Applies to:** `src/**/*.csproj`
- **Checked by:** review (WI: project-reference topology test; today only `test:StorageBoundaryArchitectureTests.TfsObjectModelModule_HasNoProjectReferenceToStorageFileSystem`)
- **Source:** ADR-0007, ADR-0022
- **Forbidden:** a reference from a net10 project to `DevOpsMigrationPlatform.TfsMigrationAgent`; circular references.

### R-ALL-002: External SDKs are reached only through ports

Module, orchestrator and domain code calls Azure DevOps and TFS Object Model APIs only through Abstractions interfaces implemented in connector projects.

- **Why:** ports keep the core testable on the Simulated connector.
- **Applies to:** system:agent, system:modules
- **Checked by:** review
- **Source:** ADR-0023

### R-ALL-003: Shared contracts live in the Abstractions projects

An interface or type used by more than one slice, module or connector is defined in `DevOpsMigrationPlatform.Abstractions`, `.Abstractions.Agent`, `.Abstractions.ControlPlane` or `.Abstractions.Storage`, which hold only interfaces, records and DTOs.

- **Why:** shared ownership must be visible and multi-targeted.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**`
- **Checked by:** `test:AbstractionsPortArchitectureTests.WorkerEventWriterPort_IsDefinedInAbstractionsAgent` (partial); script:`.github/workflows/governance.yml` (ADR tripwire)
- **Source:** ADR-0023, ADR-0031

### R-ALL-004: Every run goes CLI to control plane to agent

The CLI builds a `Job` with its `ConfigPayload` and submits it to the control plane over HTTP; agents lease it, and the TUI only views jobs.

- **Why:** one execution path keeps leasing, telemetry and entitlement in one place.
- **Applies to:** system:cli, system:control-plane, system:agent
- **Checked by:** review
- **Source:** ADR-0009, ADR-0015
- **Forbidden:** module execution, cursor writes or package writes in CLI or TUI code.

### R-ALL-005: net481 is confined to the TFS path

Only `TfsMigrationAgent` and `Infrastructure.TfsObjectModel` target net481 alone; shared libraries multi-target `net481;net10.0` and every other project targets net10.0.

- **Why:** the TFS Object Model needs .NET Framework and Windows; nothing else does.
- **Applies to:** `src/**/*.csproj`
- **Checked by:** review (WI: csproj target-framework test)
- **Source:** ADR-0018

### R-ALL-006: Services receive dependencies by constructor injection

Every service, orchestrator and module receives its dependencies through its constructor, and each service group is registered by one `Add*Services` extension method.

- **Why:** explicit dependencies keep composition testable.
- **Applies to:** `src/**`
- **Checked by:** review
- **Source:** constitution IX
- **Forbidden:** service locator calls, static mutable state, `new` of a registered service in production code.

### R-ALL-007: Runtime configuration is bound through IOptions

Services read configuration only as `IOptions<T>`/`IOptionsSnapshot<T>` of sealed options classes with `init` properties and a `SectionName`, registered with `AddSchemaEntry<T>()`.

- **Why:** one binding path keeps `migration.schema.json` generated and validated.
- **Applies to:** `src/**`
- **Checked by:** review
- **Source:** ADR-0008, ADR-0028
- **Forbidden:** raw `IConfiguration` or `Environment.GetEnvironmentVariable` reads in services or modules; branching on environment name.

### R-ALL-008: Tests use MSTest and strict mocks

Tests use MSTest with Moq in `MockBehavior.Strict`.

- **Why:** strict mocks fail on unexpected calls instead of hiding them.
- **Applies to:** `tests/**`
- **Checked by:** review (WI: analyser or test; 73 files use loose mocks today)
- **Source:** constitution VIII

### R-ALL-009: Async code awaits and forwards cancellation

Production code awaits tasks end to end and forwards every `CancellationToken` to the calls it makes.

- **Why:** blocking waits deadlock hosts and lost tokens stop shutdown.
- **Applies to:** `src/**`
- **Checked by:** review (WI: analyser)
- **Source:** constitution X.8
- **Forbidden:** `.Result` and `.Wait()` on a `Task` or `ValueTask`.

### R-ALL-010: Breaking config or package schema changes carry an upgrader

A breaking change to configuration or package schema increments its version and ships an upgrader or a load-time rejection with a rewrite recipe.

- **Why:** packages and configs outlive the binary that wrote them.
- **Applies to:** system:package, system:platform
- **Checked by:** review
- **Source:** ADR-0028

### R-ALL-011: Secrets stay out of source, logs and command lines

Credentials travel in the job configuration payload, never in CLI arguments, source files or logs.

- **Why:** leaked credentials reach customer systems.
- **Applies to:** `src/**`
- **Checked by:** script:`.github/workflows/governance.yml` (gitleaks)
- **Source:** ADR-0008, ADR-0031

### R-ALL-012: Known vulnerable packages block merge

CI scans packages for known vulnerabilities, and a HIGH or CRITICAL finding blocks merge unless an issue records its rationale.

- **Why:** shipped tools run inside customer networks.
- **Applies to:** `Directory.Packages.props`
- **Checked by:** review (WI: add the scan job; none exists today)
- **Source:** constitution X.15

### R-ALL-013: Package versions are pinned centrally

Every package version is pinned in `Directory.Packages.props`.

- **Why:** reproducible builds.
- **Applies to:** `Directory.Packages.props`, `**/*.csproj`
- **Checked by:** review
- **Source:** constitution X.17
- **Forbidden:** floating or wildcard versions.

### R-ALL-014: Every C# file starts with the SPDX header

Each `.cs` file begins with `// SPDX-License-Identifier: AGPL-3.0-only` and `// Copyright (c) Naked Agility Limited`.

- **Why:** licence compliance per file.
- **Applies to:** `**/*.cs`
- **Checked by:** build:SA1633 as error (`.editorconfig`)
- **Source:** constitution X.17

### R-ALL-015: Net10 hosts use ServiceDefaults

Every net10 host calls `AddServiceDefaults()` for OpenTelemetry, health checks and resilience.

- **Why:** one telemetry and health baseline across hosts.
- **Applies to:** `src/DevOpsMigrationPlatform.ControlPlaneHost/**`, `src/DevOpsMigrationPlatform.MigrationAgent/**`
- **Checked by:** review
- **Source:** constitution stack

### R-ALL-016: Runtime guards exist only at net481 crash boundaries

Runtime-specific behaviour sits behind shared interfaces with target-specific implementations, and a guard clause appears only to prevent a crash at a genuine net481/net10 boundary.

- **Why:** guards that skip behaviour hide missing features.
- **Applies to:** system:agent, system:modules, system:connectors
- **Checked by:** `test:Net481GuardedTypesContractTests.Type_IsAvailable_ForNet481Build` (partial)
- **Source:** ADR-0018
- **Forbidden:** defensive null-service, enablement or fail-fast guards; DI differences that hide a net481 implementation; orchestration branching on target framework.

### R-ALL-017: Type names carry their taxonomy role

Interfaces are `I<Domain><Role>` and implementations `<Domain><Role>`, where Role is a lexicon role term.

- **Why:** names show ownership and purpose at first read.
- **Applies to:** `src/**`
- **Checked by:** `test:ToolTaxonomyArchitectureTests.WorkItemsModule_ContainsNoTypeNamedTool` (partial)
- **Source:** ADR-0029, ADR-0030

### R-ALL-018: A new concern declares its seam before code

The spec or plan for a new concern names its seam owner, public surface, adapter responsibilities and forbidden parallel entry points.

- **Why:** seam ownership is cheapest to settle before code exists.
- **Applies to:** `specs/**`
- **Checked by:** skill:nkda-engineering-practice:check-plan-against-architecture
- **Source:** ADR-0017

### R-ALL-019: An extension owns a separate domain object

An `IModuleExtension` handles a domain object with its own identity, leaves the core entity complete without it, and writes in its own operation.

- **Why:** intrinsic data inside an extension produces broken entities when it is off.
- **Applies to:** system:modules, system:agent
- **Checked by:** review
- **Source:** ADR-0019

### R-ALL-020: Models and DTOs are immutable

Model and DTO types use records, `init` properties or constructor assignment.

- **Why:** immutable data makes resume and replay deterministic.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**`
- **Checked by:** review

### R-ALL-021: Type names spell AzureDevOps

Type names use `AzureDevOps`, not `Ado`/`ADO`.

- **Why:** one spelling keeps search and naming consistent.
- **Applies to:** `src/**`, `tests/**`
- **Checked by:** review
- **Source:** coding standards

### R-ALL-022: Exceptions are never swallowed

A caught exception is rethrown, translated at a seam, or logged with structured failure context and surfaced as a failure.

- **Why:** a silent catch is a silent data loss.
- **Applies to:** `src/**`
- **Checked by:** review

### R-ALL-023: Shared multi-targeted contracts are tested on both frameworks

A contract in a `net481;net10.0` project has tests that run on both target frameworks.

- **Why:** net481 parity is only real if it is exercised.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**`, `src/DevOpsMigrationPlatform.Infrastructure.Agent/**`
- **Checked by:** `test:Net481GuardedTypesContractTests.Type_IsAvailable_ForNet481Build` (partial; WI)
- **Source:** ADR-0018
```

### `docs/specs/seams.md` (index rows proposed by this area)

| ID | Seam | Owner | Kind | Full entry |
| --- | --- | --- | --- | --- |
| S-ALL-001 | Worker-event channel | system:agent `Abstractions.Agent/Telemetry/IWorkerEventSink.cs` + system:control-plane `ControlPlane/Controllers/WorkerEventsController.cs` | http | here, in full (two owners) |
| S-ALL-002 | Identity mapping | `Abstractions.Agent/Identity/IIdentityMappingService.cs` | in-process | here, in full (consumed by all modules) |
| S-MOD-? | Node translation | `Abstractions.Agent/Tools/INodeTranslationTool.cs` | in-process | modules/contracts.md |
| S-MOD-? | Field transform | `Abstractions.Agent/Tools/IFieldTransformTool.cs` | in-process | modules/contracts.md |
| S-AGT-? | Orchestration | concrete `I*Orchestrator` files in Abstractions.Agent | in-process | agent/contracts.md |
| S-PKG-001 | Package access | package report | | package/contracts.md |

```markdown
### S-ALL-001: Worker-event channel

The single path for agent telemetry to the control plane and on to clients.

- **Owner:** system:agent `src/DevOpsMigrationPlatform.Abstractions.Agent/Telemetry/IWorkerEventSink.cs`; system:control-plane `src/DevOpsMigrationPlatform.ControlPlane/Controllers/WorkerEventsController.cs`
- **Consumers:** system:cli (stream and telemetry reads)
- **Kind:** http
- **Surface:**
  | Verb | Route | Request | Response |
  | --- | --- | --- | --- |
  | POST | `/workers/{workerId}/events` | `WorkerEventBatch` | 2xx |
  | GET | `/jobs/{jobId}/stream?from={seq}` | — | SSE of sequenced events |
  | GET | `/jobs/{jobId}/telemetry` | — | job metrics |
- **Guarantees:**
  1. Batches are sequence-numbered and the job store is append-only.
  2. A client reconnecting with `from={seq}` receives every later event once.
  3. A new telemetry kind is a new `WorkerEventKind` and one control-plane dispatch case.
- **Forbidden:** per-signal agent endpoints; workers injecting `UnifiedWorkerEventWriter` directly.
- **Checked by:** `test:AbstractionsPortArchitectureTests.Workers_DoNotInjectConcreteUnifiedWorkerEventWriter`
- **Source:** ADR-0020, ADR-0023

### S-ALL-002: Identity mapping

The one way any module resolves a source identity to a target identity.

- **Owner:** system:agent `src/DevOpsMigrationPlatform.Abstractions.Agent/Identity/IIdentityMappingService.cs`
- **Consumers:** system:modules
- **Kind:** in-process interface
- **Surface:** `IIdentityMappingService`
- **Guarantees:**
  1. Every module uses the same mapping for the same source identity in a run.
- **Forbidden:** module-local identity matching engines.
- **Checked by:** review
- **Source:** ADR-0017
```

### `docs/specs/lexicon.md`

```markdown
- **Package:** the folder tree export writes and import reads; the source of truth for a migration.
  - **Not:** artefact store, archive, bundle, progress database.
  - **In code:** `IPackageAccess`, `.migration/`
- **Artefact:** a file or binary stored in the package.
- **Phase:** one of Inventory, Export, Prepare, Import, Validate.
  - **In code:** `Job.Kind`
- **Inventory:** counts and catalogues source items without writing migration data.
- **Export:** reads the source system and writes the package.
- **Prepare:** validates package evidence for target readiness before import.
- **Import:** reads the package and writes the target system.
- **Validate:** compares source and target after import.
- **Migrate:** the job kind that runs all phases in order.
  - **Not:** migration (as a generic noun), direct migration.
- **Job:** a unit of work submitted to the control plane, identified by kind, carrying its config payload.
  - **Not:** MigrationJob, DiscoveryJob.
  - **In code:** `Job`, `Job.Kind`, `ConfigPayload`
- **Job Task:** one planned module and phase step within a job.
- **Control Plane:** the service that admits, leases and reports jobs and never executes them.
- **Agent:** the runtime host that leases jobs and runs phases.
  - **In code:** `MigrationAgent`, `TfsMigrationAgent`
- **TFS Migration Agent:** the net481, Windows-only agent that runs TFS Object Model work.
  - **Not:** TFS Export Agent, TFS exporter subprocess, Job Engine.
- **Worker:** the dispatcher inside an agent that runs a job's modules and orchestrators.
- **Lease / Heartbeat / Entitlement:** an agent's time-limited claim on a job / its renewal signal / the licence snapshot checked at admission and renewal.
- **Module:** the phase entry point for one data type, implementing `IModule`.
- **Analyser:** a component that reads package data after inventory and writes analysis artefacts, implementing `IAnalyser`.
- **Connector:** the adapter set for one external system: Simulated, AzureDevOpsServices or TeamFoundationServer.
- **Source system / Target system:** the system migrated from / to.
- **Source (role):** a read-side connector seam that streams data, e.g. `IWorkItemRevisionSource`.
- **Orchestrator, Processor, Lifecycle, Resolver, Strategy, Adapter, Registry, Service, Factory, Store, Provider, Client, Sink, Builder, Accessor, Validator:** role terms as defined in taxonomy-naming 15–93 (one line each, copied verbatim apart from the Store example, which names `IPackageAccess`).
- **Tool:** a pure, stateless engine for one concern, registered as a singleton.
  - **Not:** a type that performs package or target I/O (that is a Service).
- **Capability / Contract / Seam:** a concern scope / an `I*` abstraction shape / the one runtime point where a capability is consumed.
- **Checkpoint / Cursor:** a durable progress marker / the package path of the last completed item.
  - **Not:** watermark table, progress database.
- **IdMap:** the source-to-target ID record in `Checkpoints/idmap.db`.
- **Telemetry channel:** the three logical channels: OTel signals, progress events, diagnostic logs, all carried on S-ALL-001.
- **Deployment mode:** Standalone, Self-hosted or Hosted.
- **Operator:** the human directing a migration or an agent session; never an agent or repository text.
- **Maintainer:** the accountable human named in `.agents/OWNERS`.
```

### `docs/specs/systems.md`

Every project under `src/` (20) and `tests/` (12) is assigned to exactly one system.

```markdown
- package (PKG): src/DevOpsMigrationPlatform.Abstractions.Storage, src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem, src/DevOpsMigrationPlatform.Infrastructure.Storage.AzureBlob
- control-plane (CP): src/DevOpsMigrationPlatform.Abstractions.ControlPlane, src/DevOpsMigrationPlatform.ControlPlane, src/DevOpsMigrationPlatform.ControlPlaneHost, src/DevOpsMigrationPlatform.Infrastructure.ControlPlane, tests/DevOpsMigrationPlatform.ControlPlane.Tests, tests/DevOpsMigrationPlatform.Infrastructure.ControlPlane.Tests
- agent (AGT): src/DevOpsMigrationPlatform.Abstractions.Agent, src/DevOpsMigrationPlatform.Infrastructure.Agent, src/DevOpsMigrationPlatform.MigrationAgent, src/DevOpsMigrationPlatform.TfsMigrationAgent, tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests, tests/DevOpsMigrationPlatform.MigrationAgent.Tests, tests/DevOpsMigrationPlatform.TfsMigrationAgent.Tests
- connectors (CNX): src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps, src/DevOpsMigrationPlatform.Infrastructure.Simulated, src/DevOpsMigrationPlatform.Infrastructure.TfsObjectModel, tests/DevOpsMigrationPlatform.Infrastructure.AzureDevOps.Tests, tests/DevOpsMigrationPlatform.Infrastructure.Simulated.Tests
- modules (MOD): src/DevOpsMigrationPlatform.Infrastructure.Agent/Modules, src/DevOpsMigrationPlatform.Infrastructure.Agent/WorkItems, src/DevOpsMigrationPlatform.Infrastructure.Agent/Teams, src/DevOpsMigrationPlatform.Infrastructure.Agent/Identity, src/DevOpsMigrationPlatform.Infrastructure.Agent/Tools, tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/Modules, tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/WorkItems, tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/Teams, tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/Identity, tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/Tools
- cli (CLI): src/DevOpsMigrationPlatform.CLI.Migration, tests/DevOpsMigrationPlatform.CLI.Migration.Tests
- platform (PLT): src/DevOpsMigrationPlatform.Abstractions, src/DevOpsMigrationPlatform.Infrastructure, src/DevOpsMigrationPlatform.ServiceDefaults, src/DevOpsMigrationPlatform.AppHost, src/DevOpsMigrationPlatform.SchemaGenerator, tests/DevOpsMigrationPlatform.Abstractions.Tests, tests/DevOpsMigrationPlatform.Infrastructure.Tests, tests/DevOpsMigrationPlatform.SchemaGenerator.Tests, tests/DevOpsMigrationPlatform.Testing.Dsl
```

Proof of totality (project → system): Abstractions PLT; Abstractions.Agent AGT; Abstractions.ControlPlane CP;
Abstractions.Storage PKG; AppHost PLT; CLI.Migration CLI; ControlPlane CP; ControlPlaneHost CP; Infrastructure PLT;
Infrastructure.Agent AGT (MOD folders carved out); Infrastructure.AzureDevOps CNX; Infrastructure.ControlPlane CP;
Infrastructure.Simulated CNX; Infrastructure.Storage.AzureBlob PKG; Infrastructure.Storage.FileSystem PKG;
Infrastructure.TfsObjectModel CNX; MigrationAgent AGT; SchemaGenerator PLT; ServiceDefaults PLT; TfsMigrationAgent AGT.
Tests: Abstractions.Tests PLT; CLI.Migration.Tests CLI; ControlPlane.Tests CP; Infrastructure.Agent.Tests AGT (MOD
folders carved out); Infrastructure.AzureDevOps.Tests CNX; Infrastructure.ControlPlane.Tests CP;
Infrastructure.Simulated.Tests CNX; Infrastructure.Tests PLT; MigrationAgent.Tests AGT; SchemaGenerator.Tests PLT;
Testing.Dsl PLT; TfsMigrationAgent.Tests AGT. 20 + 12 = 32, none unassigned, none twice at project level.

## 4. Merge clusters and open questions

**Merge clusters**
- M1 one-seam rule (5 files): constitution entry rule 6, architecture-boundaries 28, capability-ethos 1–5/8, surface-usage 1–4, coding-standards 48–49, capability-seam-contract → **R-CON-006**.
- M2 no-stubs/full connectors (4 files): entry rule 10, constitution XI + reject 573–574, coding-standards 89, runtime-compat 2 + intent → **R-CON-010**.
- M3 Source→Files→Target: entry 1, constitution I + reject 509, boundaries 6, coding-standards 84, product-vision, ADR summary → **R-CON-001**.
- M4 only agents write: entry 2, boundaries 23, ADR summary 0005 → **R-CON-002**.
- M5 CP no execution: entry 3, constitution VI CP + reject 514, boundaries 11 → **R-CON-003**.
- M6 streaming: entry 4, constitution II + rejects 506–507, boundaries 2/3/14, coding-standards 64/86 → **R-CON-004** (+ R-PKG enumeration order).
- M7 guards: boundaries 29, coding-standards 76–79, runtime-compat 1/3/4/6, ADR-0018 → **R-ALL-016**.
- M8 DI/options: constitution IX, stack, rejects 529–539, boundaries 27, coding-standards 44 → **R-ALL-006/007**.
- M9 Tool definition (3 conflicting texts) → lexicon **Tool** (pure).
- M10 TFS agent naming (subprocess vs polling agent) → lexicon **TFS Migration Agent**, R-ALL-005.

**Open questions for Martin**
1. Q1: constitution entry rules 11 (never commit/push) and 12 (stop and ask) are process. Drop from the constitution and keep in the speckit agent entry template?
2. ADR-0020 drift: `POST /agents/lease/{leaseId}/heartbeat`, `GET /jobs/{jobId}/progress`, `/diagnostics`, `/snapshot`, `/bootstrap`, `/tasks` all exist. Which are read endpoints allowed beside the stream, and is lease heartbeat in scope of "heartbeat payloads" (i.e. must move to the channel)?
3. CLI.Migration.csproj references `Abstractions.Agent` and `Infrastructure.Simulated`, breaking rule 20a and ADR-0007. Change the code, or amend the topology (Standalone needs Simulated?)?
4. Constitution says the control plane store is PostgreSQL via EF Core, but there is no `DbContext` in `src/`; Postgres is only provisioned by AppHost. Is persistence a backlog item (change the code) or is the rule dropped?
5. Moq Strict: 73 test files use default/loose mocks. Enforce (work item) or drop the Strict rule?
6. "Touched classes remediated first" (boundaries 30, coding-standards 20–25) is a process rule. Move to workflow.json, or keep as an R-ALL rule checked by review?
7. "Source" means both the system migrated from and a read-side seam role. Keep both with distinct lexicon headwords ("Source system", "Source (role)")?
8. systems.md: modules live inside `Infrastructure.Agent` and its tests project. Is a folder-level carve-out acceptable to `docs-check` (longest path wins), or should MOD be merged into AGT, or the modules moved to their own project (work item)?
9. Package tests live in `Infrastructure.Agent.Tests/Storage/Package`; should that folder also be carved out to PKG like MOD?
10. Rule R-ALL-021 (no `Ado`): apply to tests too (rename two test classes) or `src/` only?
11. `decision-records-summary.md` dropped whole (ADR digest); confirm nothing replaces it beyond `docs/adr/`.
