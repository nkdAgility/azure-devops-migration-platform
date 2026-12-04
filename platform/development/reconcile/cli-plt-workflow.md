# Reconcile report: CLI, PLATFORM and process/workflow text (ADMP #228)

Area: CLI/TUI (CLI), PLATFORM (PLT: build, test ladder, CI, hosting), all process/workflow text.
Verified against HEAD of worktree `228-adopt-nkda-speckit-670a9b` (2026-12-02). No repo file edited.

Rulings applied: Q1-Q11 (spec-format-proposal.md); change classes and Class C consent dropped; the
ADR-required CI job is kept; test-ladder and category-tag rules, build/test/live-E2E commands, net481
and connector coverage checks are kept. Process rules go to speckit targets:
`constitution` (R-CON), `workflow.json`, `done-checks.json`, `admp-checks` extension, or `drop`.

Note on sources: the brief says 14 workflow files; `.agents/20-guardrails/workflow/` holds 12 on HEAD
(listed below). Nothing else exists under that folder.

---

## 1. Coverage table

| Source file | Stmts | keep | correct | change code | drop | merge |
| --- | --- | --- | --- | --- | --- | --- |
| 20-guardrails/domains/cli-tui-rules.md | 16 | 3 | 6 | 3 | 3 | 1 |
| 30-context/domains/cli-commands.md | 14 | 6 | 5 | 0 | 1 | 2 |
| 30-context/domains/ui-mode-summary.md | 30 | 0 | 2 | 0 | 2 | 26 |
| workflow/backlog-item-dod.md | 16 | 0 | 0 | 0 | 10 | 6 |
| workflow/backlog-item-workflow.md | 24 | 0 | 0 | 0 | 22 | 2 |
| workflow/completion-protocol.md | 22 | 0 | 0 | 0 | 14 | 8 |
| workflow/definition-of-done.md | 46 | 4 | 3 | 2 | 15 | 22 |
| workflow/delivery-quality-rules.md | 17 | 0 | 0 | 0 | 6 | 11 |
| workflow/documentation-rules.md | 17 | 0 | 0 | 0 | 17 | 0 |
| workflow/engineering-nonfunctional-rules.md | 30 | 3 | 0 | 0 | 12 | 15 |
| workflow/failing-tests-workflow.md | 15 | 1 | 0 | 0 | 2 | 12 |
| workflow/live-test-environment.md | 28 | 10 | 8 | 1 | 7 | 2 |
| workflow/spec-coverage-completeness.md | 5 | 0 | 0 | 0 | 1 | 4 |
| workflow/test-first-workflow.md | 16 | 0 | 0 | 0 | 12 | 4 |
| workflow/testing-rules.md | 30 | 10 | 4 | 1 | 6 | 9 |
| core/change-governance.md | 14 | 1 | 1 | 0 | 11 | 1 |
| 20-guardrails/README.md | 6 | 0 | 0 | 0 | 6 | 0 |
| 30-context/README.md | 4 | 0 | 0 | 0 | 4 | 0 |
| 10-contracts/change-classes.yaml | 3 | 0 | 0 | 0 | 3 | 0 |
| 10-contracts/consent-policy.yaml | 10 | 0 | 0 | 0 | 6 | 4 |
| 10-contracts/routing-catalog.yaml | 9 | 0 | 0 | 0 | 8 | 1 |
| .specify/extensions.yml | 25 | 0 | 0 | 0 | 6 | 19 |
| platform/development/definition-of-practice.json | 22 | 8 | 4 | 0 | 6 | 4 |
| **Total** | **420** | **46** | **33** | **7** | **180** | **154** |

"merge" in workflow files almost always means the statement survives once in a speckit target
(done-checks.json / workflow.json / constitution) or in an R-PLT/R-CLI entry; the target is named.

---

## 2. Statement table

Abbreviations: `QC` = `src/DevOpsMigrationPlatform.CLI.Migration/Commands/QueueCommand.cs`,
`CPC` = `src/DevOpsMigrationPlatform.CLI.Migration/JobRunners/ControlPlaneClient.cs`,
`PRG` = `src/DevOpsMigrationPlatform.CLI.Migration/Program.cs`, `B` = `build.ps1`,
`MAIN` = `.github/workflows/main.yml`, `GOV` = `.github/workflows/governance.yml`,
`DoP` = `platform/development/definition-of-practice.json`.
Targets: `cli/rules.md`, `cli/README.md`, `cli/architecture.md`, `platform/rules.md`,
`constitution` = `.specify/memory/constitution.md`, `WJ` = `workflow.json`, `DC` = `done-checks.json`,
`EXT` = `admp-checks` extension.

### 2.1 `.agents/20-guardrails/domains/cli-tui-rules.md`

| Line | Statement | Verdict | Evidence | Target | Work item |
| --- | --- | --- | --- | --- | --- |
| 3 | Rules mandatory for CLI/TUI code | drop | every rule blocks (format §1) | - | |
| 7 | CLI counters from `GET /jobs/{id}/telemetry` polling | correct | `TelemetryPoller` has no caller (rg `new TelemetryPoller` = 0); counters come from `GET /jobs/{id}/bootstrap` `.Metrics`: QC:841-843, QC:1170-1172, `Views/TuiMainView.cs:234-240` | R-CLI-002 | delete dead `Views/TelemetryPoller.cs` |
| 8 | Stage/cursor via `GET /jobs/{id}/progress?follow=true` | correct | live data via unified `GET /jobs/{jobId}/stream?from={seq}`: CPC:139-227; QC:300,473,695,853,1159; ADR-0020 | R-CLI-001 | |
| 9 | TUI Metrics panel polls `/telemetry` | correct | `TuiMainView.cs:234-240` takes metrics from bootstrap | R-CLI-002 | |
| 10 | TUI Progress/Log subscribe `/progress?follow` and `/diagnostics?follow` | correct | `Views/TuiLogView.cs:227,250,273` use `StreamJobAsync`; doc comment at TuiLogView.cs:23-27 is stale | R-CLI-001 | fix stale XML doc in TuiLogView.cs:23-27 |
| 14 | No in-process `IProgressSink` in CLI/TUI | change the code | violated: QC:89 `services.AddSingleton<IProgressSink, AnsiProgressSink>()`; `Views/AnsiProgressSink.cs:14` | R-CLI-003 | remove AnsiProgressSink registration or rule it a local-only exception (open Q2) |
| 15 | `ProgressEvent.Metrics` not a counter source | change the code | violated: QC:352, QC:729-731, QC:1236-1249, QC:1516-1524, QC:2333-2339, TuiLogView.cs:255,309-311 read `evt.Metrics` | R-CLI-002 | route these counters through bootstrap/telemetry metrics |
| 15 | Metrics null for .NET 10 agents; set only by TFS subprocess | drop | explanation, not rule; `Abstractions/Streaming/ProgressEvent.cs:76` documents it | - | |
| 16 | CLI/TUI never write package; no `IArtefactStore` write methods | correct | name drift: `IArtefactStore` still exists (`Abstractions.Storage/IArtefactStore.cs`) but the caller seam is `IPackageAccess` (ADR-0016); CLI csproj references no Storage project | merge -> R-CON (Only agents write the package) + R-CLI-004 | |
| 20 | Commands match cli-commands.md; no undocumented options | correct | cli-commands.md omits `discovery dependencies/inventory` (PRG:64-77), `agent start` (PRG:145-153), `--dry-run` (`Settings/BaseCommandSettings.cs:27`), `--url` (`ControlPlaneBaseCommandSettings.cs:36`), `--job` on tui (`TuiCommandSettings.cs:15`) | R-CLI-005 | update reference |
| 21 | CLI change updates cli-commands.md and cli-guide.md | merge | docs map DoP:290-293; docs-check per system | WJ docs map (keep `cli-command` entry) | |
| 22 | CLI change has a launch.json profile | keep | `.vscode/launch.json` (39 profiles) | DC `cli-launch-profile` | |
| 26 | Every `MigrationCounters` counter has a row in `BuildProgressRenderable`, order Identities -> Nodes -> Teams -> WorkItems | correct | actual order WorkItems (row 1) then Identities, Nodes, Teams: QC:1936,2034,2061,2087; dependency row QC:2113 | R-CLI-006 | |
| 30 | Non-zero exit on failure, exit code documented in cli-guide.md | keep (first half) / change the code (second) | `docs/cli-guide.md:105-106` mentions non-zero only generically; no exit-code table | R-CLI-007 | add exit-code table to cli-guide |
| 34-35 | Mode-to-view contract in `docs/ui-mode-contract.md`; changes update it and tests | keep | `docs/ui-mode-contract.md` exists; ADR-0015 | R-CLI-008 | |
| 36 | `queue` is submission, view chosen by job `Kind` | keep | PRG:84-85 ("Behaviour is determined by the 'mode' field") | R-CLI-008 | |
| 37 | Shared-task-view detail belongs in ui-mode-contract.md | drop | placement advice | - | |

### 2.2 `.agents/30-context/domains/cli-commands.md`

| Line | Statement | Verdict | Evidence | Target | Work item |
| --- | --- | --- | --- | --- | --- |
| 7 | Binary `devopsmigration` | keep | PRG:57 | cli/README.md Is | |
| 15 | `queue` submits Inventory, Dependencies, Export, Prepare, Import, Migrate | keep | PRG:85 | cli/README.md Does | |
| 16 | `prepare` submits Prepare through CP + agent | correct | PRG:81 "Validate config, compute configHash, print planned modules. No job is submitted." but `PrepareCommand.cs:101` streams a job | R-CLI-005 / open Q3 | reconcile description vs behaviour |
| 19-22 | queue options `--follow --level --force-fresh --diagnostics` | keep | `Settings/QueueCommandSettings.cs:22-34` | docs/cli-guide.md (guide) | |
| 26-33 | manage list/status/progress/diagnostics/pause/resume/cancel/login/logout | keep | PRG:91-131 | cli/README.md Does | |
| 39-44 | config new/set/get; key `scenario-folder` | keep | PRG:161-177; `Configuration/UserPreferencesService.cs:147` | cli/README.md Does | |
| 50-51 | `tui`, `controlplane start` | correct | also `agent start` (PRG:145-153) and `discovery` branch (PRG:64-77) missing | cli/README.md Does | |
| 57-60 | global options `-c`, `--verbose`, `--disable-telemetry`, `--port` | correct | `--port` is CP-command only (`ControlPlaneBaseCommandSettings.cs:26`); `--dry-run` missing (`BaseCommandSettings.cs:27`) | guide | |
| 62-67 | config resolution order: --config, env, preferences, ./scenarios, *.json | correct | `Configuration/ScenarioSelector.cs:15-59`: env var, preferences, `./scenarios`, `*.json` (explicit `--config` precedes the selector) | guide | |
| 71 | manage/config/controlplane are branches | correct | also `discovery`, `agent` (PRG:64,145) | drop (derivable) | |
| 72 | CLI never executes migration logic | merge | R-CON "Control Plane coordinates"; `discovery` runs locally (PRG:63 "run locally, no control plane required") | R-CLI-004 / open Q4 | |
| 73 | Counters from CP telemetry not sinks | merge | | R-CLI-002 | |
| 74 | Constraints enforced by cli-tui-rules.md | drop | pointer | - | |
| - | `LogsCommand` exists but is not registered | (finding) | `Commands/LogsCommand.cs:20`, absent from PRG | - | delete or register LogsCommand |

### 2.3 `.agents/30-context/domains/ui-mode-summary.md`

All 26 mode-mapping, column and shared-view statements (lines 7-12, 26-88) duplicate the canonical
`docs/ui-mode-contract.md`: verdict **merge -> docs/ui-mode-contract.md** (guide, cited by R-CLI-008).
They are UI behaviour; none has a named proving test I could map one-to-one, so no B- entries
(backlog item: tag the ui-mode-contract tests with B-CLI IDs).

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 16-18 | Data sources telemetry / progress / diagnostics endpoints | correct | as 2.1 lines 7-10 | R-CLI-001, R-CLI-002 |
| 20 | Zero counters with progress = display bug, else system bug | drop | diagnostic advice -> docs/troubleshooting-guide.md | - |
| 22 | Never in-process sinks or `ProgressEvent.Metrics` | correct | merge with violations above | R-CLI-002, R-CLI-003 |
| 90-96 | Change rule: update contract, guides, tests | drop | duplicate of cli-tui-rules 34-35 | R-CLI-008 |

### 2.4 `workflow/testing-rules.md`

| Line | Statement | Verdict | Evidence | Target | Work item |
| --- | --- | --- | --- | --- | --- |
| 13-16 | Dual tag; only 8 canonical strings | keep | `tests/.../Architecture/TestCategoryTaxonomyArchitectureTests.cs:49,82,144` | R-PLT-001 | |
| 18-25 | Ladder table: category by makeup, budgets 50ms/500ms/30s/120s/60s/300s | keep | DoP:105-141; B:121 modes | R-PLT-002 | |
| 27 | Budget is not a classifier; over-budget test is fixed | keep | DoP ladder | R-PLT-002 | |
| 28 | `SystemTest_Smoke` operator-designated only | keep | DoP:142; `MigrationAgent.Tests/SystemSmokeTests.cs` | R-PLT-003 | |
| 29 | Push tests down; reject live tests without proof; upper levels must not outnumber Unit+Domain | merge | skill `push-tests-to-faster-levels` (after_implement hook) | R-PLT-002 Checked by skill | |
| 31-41 | Touch = Tag hard gate, 5 sub-rules | keep | constitution #8; tests above | R-CON (Touch = Tag) + DC `tag-every-test` | |
| 45 | MSTest only | keep | test csproj; DoP | R-PLT-004 | |
| 46 | Code-first tests on `Testing.Dsl` tagged `CodeTest`+`DomainTests` | keep | DoP:98-101 | R-PLT-004 | |
| 47 | Reqnroll retired; no `.feature`/`[Binding]`/packages | keep | rg: no `[Binding]` or package; only doc comments at `Infrastructure.Tests/Platform/MigrationPlatformOptionsValidatorTests.cs:12`, `Infrastructure.Agent.Tests/Inventory/InventoryServiceScopeTests.cs:14` | R-PLT-004 Forbidden | strip stale Reqnroll comments |
| 48 | Naming `<Class>Tests` / `<Method>_<Condition>_<Expected>` | keep | DoP:103 `tests/**/*Tests.cs` | R-PLT-005 | |
| 52-54 | Moq or fakes; never real `FileSystemArtefactStore` or live ADO in unit tests; real FS = Simulated | correct | name drift `FileSystemArtefactStore` -> package access via `IPackageAccess` (ADR-0016) | R-PLT-002 (ladder `needs`) | |
| 58-67 | Required coverage per module (Validate/Export/Import/cursor) | correct | `IArtefactStore`/`IStateStore` -> `IPackageAccess` (ADR-0016) | merge -> MOD rules (modules area) | |
| 71 | No vacuous assertions | merge | DoP:143-148 extraWastePatterns; skill `remove-tests-that-protect-nothing` | R-PLT-006 | |
| 72 | No `Thread.Sleep` in steps | correct | "steps" is Reqnroll vocabulary | R-PLT-006 | |
| 73 | `[Binding]` static fields / step rules | drop | Reqnroll retired | - | |
| 74 | No catch-all without re-assert | keep | review | R-PLT-006 | |
| 75 | `Assert.Inconclusive` banned without approval; prerequisites `Assert.Fail` | change the code | violation: `Infrastructure.Agent.Tests/Export/WorkItemProgressStoreFactoryTests.cs:64` | R-PLT-007 | replace with Assert.Fail or OS-conditional category (open Q6) |
| 79-84 | Every CLI command has a SystemTest-family test asserting output under `.Tests/Commands/` | keep (wanted) / change the code | `tests/.../CLI.Migration.Tests/Commands/` has no tests for manage list/status/pause/resume/cancel/login/logout, tui, config new, controlplane start, agent start, discovery | R-CLI-009 | backlog: add missing command system tests |
| 88-89 | System-test OTel evidence under `.output/workingtests/<Test>/.otel-diagnostics/` | correct | DoP:161-163 path is `.output/workingtests/<TestName>-<ts>/.otel-diagnostics/<ts>/` | DoP evidenceSources (keep there) | |

### 2.5 `workflow/live-test-environment.md`

Pending wording (176 hand-over) is the proposed correction where it applies. Caution: the `LiveRun`
harness is **not on HEAD** (`tests/DevOpsMigrationPlatform.CLI.Migration.Tests/TestUtilities/LiveRun`
does not exist; `AZDEVOPS_SYSTEM_TEST_PAT` is still read by `tests/DevOpsMigrationPlatform.Testing.Dsl/SystemTests/SystemTestEnvironment.cs`
and set by MAIN:147-161). The corrected entries are true only once the #176 branch merges; they must
land in the same change or after it (open Q1).

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 3 | Status ratified, ADR-0034 | drop | status/date banned (format §3) | - |
| 5,7 | Purpose; adopted from Migration Tools PR #3221 | drop | history | - |
| 13-14 | Source/target orgs, "Target state" | correct | pending: "Shared with Migration Tools" | R-PLT-010 |
| 15 | Legacy `nkdagility-preview` current | correct | pending: delete row; but HEAD scenarios still use it (`scenarios/SystemTest-Live-*.json`) | R-PLT-010 / Q1 |
| 17 | Only listed orgs | keep | | R-PLT-010 |
| 21 | Entra token accepted where PAT is | keep | MAIN:154 comment, MAIN:158-160 | R-PLT-011 |
| 25-26 | CI OIDC shared test app; local `az login` | keep | MAIN:138-145; `infra/test-env` exists | R-PLT-011 |
| 28-31 | token on process only, masked, never written, fresh per run | keep | MAIN:155-160 (`::add-mask::`, cleared after) | R-PLT-012 |
| 37-39 | env vars AZDEVOPS_SYSTEM_TEST_* / SOURCE_* / TARGET_* | correct | pending: `LIVE_RUN_TOKEN`, `LIVE_RUN_ID` (not on HEAD) | R-PLT-013 |
| 40 | `DEVOPS_MIGRATION_TEST_STORAGE` per run | keep | | R-PLT-013 |
| 42 | Ephemeral CP port, kill-on-close job object (#180) | keep | | guide (docs/live-system-testing-guide.md) |
| 46-48 | Run id `<issue>-<invocation-id>`, manual form, never reused | correct | pending: CI sets `ci-<run_id>-<attempt>` | R-PLT-014 |
| 49 | Projects `adpe2e-<run-id>-src/-tgt` fresh and seeded | keep | | R-PLT-014 |
| 50-52 | Rewrite every endpoint; check resolved config | correct | pending line 51 wording | R-PLT-014 |
| 53 | Interim serialised runs until #176 | correct | pending: Harness bullet (LiveRun, parallel allowed) | R-PLT-014 |
| 54-56 | Delivery claims item before resources | drop | process -> WJ (claim step of engineering-delivery) | WJ |
| 60 | Prefix guard `adpe2e-` | correct | pending §5 prefix-guard wording ("Share ADMT pool", 2026-12-02) | R-PLT-015 |
| 61 | Org guard | keep | | R-PLT-015 |
| 62 | Cleanup + purge recycle bin | correct | pending: VS800076, soft delete only | R-PLT-016 |
| 63 | Stale sweep >24h by operator/nightly | keep | #224 | R-PLT-016 |
| 67-72 | Pass criteria: no module error, counts match, >=3 items field-by-field, rerun no duplicates | keep | | R-PLT-017 |
| 74 | Record checks in report and evidence file | merge | | DC `live-e2e` |
| 78 | Preflight; else BLOCKED | keep | | R-PLT-018 |
| 82-88 | Porting backlog #140-#176 | drop | plans belong on the board | - |
| 85 | #141 `RequiresLiveEnvironment` skip | drop | conflicts with Assert.Fail rule (R-PLT-007) | open Q6 |

### 2.6 `workflow/definition-of-done.md`

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 9-11 | clean build, Debug+Release, `build.ps1 install` | keep | B:121 modes `Build`,`Install` | DC `build`, R-PLT-020 |
| 15-23 | all tests pass; RED->GREEN->REFACTOR; full suite; no production-first | merge | constitution #7 | R-CON (Failing test first) + DC `full-suite` |
| 18 | No `Assert.Inconclusive` | merge | | R-PLT-007 |
| 19 | No `[Ignore]` committed | keep | | R-PLT-007 |
| 20,96 | No reachable `NotImplementedException` / `NotSupportedException("not yet")` | merge | DoP:247-250 stubPatterns | R-CON (Three connectors, no stubs) |
| 21 | No hanging tests | merge | B hard timeouts; completion-protocol 19 | R-PLT-021 |
| 27-36 | O-1..O-5 observability table | merge | owned by observability-requirements.md (AGT/ALL area) | ALL observability rules |
| 35 | O-4 CLI: progress row in `BuildProgressRenderable` | merge | | R-CLI-006 |
| 40-41 | Pipeline wiring metrics path ends "CLI polls `/telemetry`" | correct | CLI reads bootstrap metrics (QC:841) | ALL telemetry seam (CP area) |
| 43 | FAIL: counters from ProgressEvent.Metrics, IProgressSink in CLI | merge | | R-CLI-002, R-CLI-003 |
| 47-50 | DI registration, ctor injection, no `new` | merge | coding-standards (ALL) | other area |
| 54-59 | Seam integrity, five perspectives | merge | constitution #6 | R-CON (One seam) + DC `architecture-review` (skill `check-change-against-architecture`) |
| 65-67 | Scenario via launch.json, bars visible | drop | replaced by live E2E + system tests | - |
| 71-83 | Functional correctness: export non-empty, import target received, Simulated >=2 items, forbidden asserts | merge | DoP:143-148 | R-PLT-006 / DoP extraWastePatterns |
| 73 | "`IArtefactStore` contains expected file" | correct | -> `IPackageAccess` (DoP:144 already) | R-PLT-006 |
| 87-92 | Runtime evidence gate (call-site + runtime proof) | drop | superseded by live E2E pass criteria R-PLT-017 and blind review | - |
| 97-99 | No `.Result`/`.Wait()`, no secrets, no floating NuGet | merge | coding standards; gitleaks GOV:18-37 | ALL rules / R-PLT-022 |
| 104-106 | Three connectors, no stubs, TFS exemptions with warning | keep | DoP:215-263; constitution #10 | R-CON + DC `connector-coverage` (skill `cover-every-variant`) |
| 110 | doc-tasks in tasks.md updated | merge | skill `keep-docs-in-step-with-code` | DC `docs` |
| 111 | CLI change -> launch.json | merge | | DC `cli-launch-profile` |
| 112 | Host change -> build.ps1 coverage | keep | | R-PLT-023 |
| 116 | Compliance review loop to zero | drop | speckit blind review | - |
| 120-124 | Session evidence file, schema, change_class, Class C consent, CI gate | drop (change_class, consent) / open Q5 (gate) | GOV:111-170 uses `python scripts/guardrails/validate-evidence.py` | DC or drop |
| 128-156 | Summary checklist | drop | duplicate | - |

### 2.7 `workflow/completion-protocol.md`

| Line | Statement | Verdict | Target |
| --- | --- | --- | --- |
| 3 | Status ratified | drop | - |
| 11-13 | Sync with main, rerun build/tests | merge | WJ `done` stage step "sync base" |
| 14-16 | Build Debug+Release, install | merge | DC `build` |
| 17-19 | Full suite fresh, hard timeout | merge | DC `full-suite`, R-PLT-021 |
| 20-24 | Live E2E correct; TFS scenario when TFS touched; else BLOCKED | merge | DC `live-e2e` (R-PLT-017) |
| 22 | Never write a credential | merge | R-PLT-012 |
| 25-27 | Architecture compliance skill | merge | DC `architecture-review` |
| 28-30 | Map ACs to evidence | drop | speckit done gate / blind review |
| 31-38 | Clean up scratch, logs, projects, processes | drop | speckit worker close-out; project cleanup -> R-PLT-016 |
| 42-59 | Completion report sections | drop | speckit PR template / completion report |
| 61-70 | Auto-merge rule, verifier >=90%, consent-policy standing auth | drop | speckit merge-queue model; consent-policy dropped |

### 2.8 `workflow/backlog-item-dod.md`, `backlog-item-workflow.md`

All statements are process (Backlog Item flow, labels, worktree per item, manager cadence, pre-start
assessment, right-sizing, breakdown, parents, automation skills). Verdict **drop**: speckit's
engineering-delivery workflow (states, gates, pull order) replaces them. Survivors:

| Source:line | Statement | Verdict | Target |
| --- | --- | --- | --- |
| dod:16-18 | Three connectors per phase; no Null*Adapter without ADR; connector-coverage-check | merge | R-CON + DC `connector-coverage` |
| dod:22 | `SystemTest_Live` against ADO, and TFS when in scope | merge | DC `live-e2e` |
| dod:23 | Rerun/interrupt-resume no duplicates | merge | R-CON (Everything resumes); R-PLT-017 item 4 |
| dod:33-34 | Operator doc + scenario example; config options in reference and schema | merge | WJ `done` checklist / DC `docs` |
| dod:35 | CLI help matches behaviour | merge | R-CLI-005 |
| dod:37 | Progress visible in `queue --follow` and TUI | merge | R-CLI-006 |
| workflow:42 | Scope names agent placement (net481 vs net10) | merge | WJ `refine` stage field "runtime placement" |
| workflow:41 | Open questions asked in chat, recorded in repo | drop | Martin's global rule already covers it |

### 2.9 `workflow/delivery-quality-rules.md`

Every line duplicates DoD / testing-rules / connector rules: **merge** to R-CON (failing test first,
no stubs, three connectors), R-PLT-006, DC `build`/`full-suite`. Drop: 10 (acceptance intent aligned),
23 (warnings-as-errors not bypassed: keep only if `TreatWarningsAsErrors` is set; not verified, open Q8),
28 (scaffolding same session), 37-38 (DoD is final contract), 42-43 (touched class remediation; overlaps
skill `bring-a-file-into-compliance`), 45-50 (related).

### 2.10 `workflow/documentation-rules.md`

All 17 statements govern `.agents/` placement, `agents.md`/`copilot-instructions.md` sync, token
budgets and `git mv`. Verdict **drop**: the speckit docs format (`docs/specs/`, size limits in
`workflow.json` `specLimits`, Q6 rewrite rather than `git mv`, Q11 old files deleted) replaces them.

### 2.11 `workflow/engineering-nonfunctional-rules.md`

| Line | Statement | Verdict | Target |
| --- | --- | --- | --- |
| 7-9 | `IOptions<T>`, MigrationOptions serialization-only, SectionName | merge | config rules (other area) |
| 10-11 | Version bump + upgrader; Abstractions versioned | merge | ADR CI job R-PLT-024 + config area |
| 15-19 | API design: explicit, timeouts, idempotent retries, typed failures, SDK behind abstractions | merge | connectors/ALL rules |
| 23-28 | Persistence via package abstractions, checkpoints, atomic writes, retry/jitter, circuit breaking, degraded warning | merge | R-CON + PKG/CNX rules |
| 32-33 | Validate input; never log secrets | merge | security rules (ALL) |
| 34 | Pinned dependencies, no floating versions | keep | R-PLT-022 |
| 35-36 | Vulnerabilities tracked; CI scanning mandatory | keep (wanted) | R-PLT-022 (only gitleaks exists GOV:18-37; no dependency scan found in MAIN) -> open Q8 |
| 40-43 | Measure before optimising; stream; bounded cache; scaling bounds | drop/merge | stream -> R-CON; rest advice -> drop |
| 47-50 | Liveness/readiness, correlation IDs, alerting, runbooks | drop | aspirational, no code evidence checked; board items if wanted |
| 54-56 | ADRs; XML docs on public abstractions; feature files synced | drop | Reqnroll "feature files" retired; ADR job covers ADRs |

### 2.12 `workflow/failing-tests-workflow.md`

| Line | Statement | Verdict | Target |
| --- | --- | --- | --- |
| 10-15 | Iron law: fresh output in response | merge | R-CON (Failing test first: completion evidence) |
| 21-25 | Gate: unit, simulated, live suites with commands | keep | DoP:84-97; B:121 | DC `full-suite` (JSON below) + R-PLT-020 |
| 32-38 | Procedure rules 1-7 | merge | skill `fix-failing-tests` (engineering-practice) |
| 41-48 | Reject conditions | drop | restate the above |

### 2.13 `workflow/spec-coverage-completeness.md`

Rule (5-8) and how-to (20-34): **merge -> WJ** `plan` stage check "all call sites of a changed
member are listed" (skill `challenge-a-spec` / `check-plan-against-architecture`). Why (12-16) is
history: drop. Grep example names `FollowLogsAsync`, `StreamDiagnosticsAsync`, `GetTelemetryAsync`
no longer exist (ADR-0020).

### 2.14 `workflow/test-first-workflow.md`

| Line | Statement | Verdict | Target |
| --- | --- | --- | --- |
| 7-8 | One scenario = one session = one commit | drop | speckit package model |
| 12 | Fixed phase order | drop | speckit stages |
| 13 | Spec hardening skills | merge | `.specify/extensions.yml` after_specify (already) -> WJ |
| 14 | Capability Seam Decision in spec | merge | WJ `plan` field |
| 15 | Perspectives gate | merge | DC `architecture-review` |
| 16-18 | RED/GREEN/REFACTOR, full suite, seams | merge | R-CON |
| 19 | `nkda-tddsn-autonomous` six artefacts mandatory | drop | superseded by skill `run-test-safety-net` (open Q7) |
| 20-21 | Scope discipline; `[Ignore]` only during session | merge | R-PLT-007 |
| 22 | Session log `.md` + `.json` evidence | drop / open Q5 | |
| 26-32 | Reject conditions | drop | duplicates |

### 2.15 `core/change-governance.md`

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 7-9 | Classify by change-classes.yaml | drop | ruling: change classes dropped | - |
| 13-16 | Class A/B/C rules | drop | ruling | - |
| 16 | Perspective evidence for all changes | merge | | DC `architecture-review` |
| 20-24 | Class C consent gate | drop | ruling | - |
| 26-33 | `Contract Change Requires ADR` CI job | correct | keep job (ruling); job GOV:171-215 checks `src/DevOpsMigrationPlatform.Abstractions*/` and `.agents/10-contracts/`; override label `class-c-approved` names a dropped concept | R-PLT-024 + open Q9 |
| 37-38 | No `git commit`/`git push` unless asked | merge | constitution #11 | R-CON |
| 44-50 | Reject conditions (class, routing, first_surfaces, ADR sync, perspectives) | drop (class, routing) / merge (ADR -> R-PLT-024) | | |

### 2.16 READMEs (`20-guardrails/README.md`, `30-context/README.md`)

All 10 statements describe the `.agents/` layout, index and authority order. **drop**: replaced by
`docs/specs/` layout, `systems.md`, `spec-find` (format §2), and Q11 deletion of old files.

### 2.17 `10-contracts/change-classes.yaml`, `consent-policy.yaml`

| Item | Verdict | Target |
| --- | --- | --- |
| classes A, B, C | drop | ruling |
| operator_consent block | drop | ruling |
| standing_authorisations.backlog-automation scope/permits | drop | speckit worker rules; Martin's global rule "branches follow the repo" |
| permits: create/delete `adpe2e-<run-id>-*` projects | merge | R-PLT-015 |
| does_not_permit: force-push, direct push to main | merge | WJ worker rules |
| does_not_permit: credentials in files | merge | R-PLT-012 |
| does_not_permit: Class C inside item | drop | ruling |

### 2.18 `10-contracts/routing-catalog.yaml`

Activities `package/agent/control-plane/cli/connectors/tests/docs/harness`, fail-closed policy,
`first_surfaces`, escalation: **drop**; `systems.md` + `spec-find -Path` replace routing (format §2).
**merge**: the path lists feed `systems.md` lines (cli: `src/DevOpsMigrationPlatform.CLI.Migration/**`,
`tests/DevOpsMigrationPlatform.CLI.Migration.Tests/**`). Drift: `src/DevOpsMigrationPlatform.CLI.*/Infrastructure/*`
and `CLI.Migration/Services/*ControlPlane*` match nothing useful (control-plane client lives in `JobRunners/`).

### 2.19 `.specify/extensions.yml`

| Hook entries | Verdict | Target |
| --- | --- | --- |
| git auto-commit hooks (17) | drop | constitution #11 / worker rules; optional prompts conflict with "never commit unless asked" |
| `before_constitution` git initialize, `before_specify` git feature | drop | speckit workflow owns branches |
| after_specify red-team, observability, connector-coverage-check | merge | WJ stage checks (refine/plan): skills `challenge-a-spec`, `make-operations-observable`, `cover-every-variant` |
| after_plan observability, plan-architecture-compliance | merge | WJ plan: `make-operations-observable`, `check-plan-against-architecture` |
| after_tasks observability, superb.review, tasks-architecture-compliance | merge | WJ tasks: `check-tasks-against-architecture` |
| before_implement superb.tdd | merge | R-CON failing test first; WJ |
| after_implement refactor, update-docs, observability, impl-arch-compliance, test-validity, test-promotion, DoD, superb.verify | merge | DC: `bring-a-file-into-compliance`, `keep-docs-in-step-with-code`, `make-operations-observable`, `check-change-against-architecture`, `remove-tests-that-protect-nothing`, `push-tests-to-faster-levels`, done checks |
| `agent-context` update | drop | no committed index (format §2) |

### 2.20 `platform/development/definition-of-practice.json`

| Line | Statement | Verdict | Evidence | Target |
| --- | --- | --- | --- | --- |
| 5-26 | rules map to `.agents/` files | correct | all paths deleted by Q11; point at `docs/specs/*` and constitution | DoP rewrite (same change) |
| 29-81 | architecture rings, forbiddenTypes, stores `IPackageAccess`, `IStateStore` | keep | matches src layout | DoP (other areas own the rules) |
| 84-97 | suites unit/simulated/live commands | keep | B:121,1082; MAIN:126-161 | R-PLT-020 |
| 98-142 | ladder, dualTagRule | keep | | R-PLT-001/002 |
| 103 | `fileGlob` `tests/**/*Tests.cs` | keep | | R-PLT-005 |
| 149-185 | evidenceSources | keep | | DoP |
| 186-198 | test projects list | correct | omits `tests/DevOpsMigrationPlatform.Testing.Dsl` (holds `SystemTests/SystemTestEnvironment.cs`) | DoP |
| 199-202 | categoryGuide -> testing-rules.md | correct | -> `docs/specs/platform/rules.md` | DoP |
| 204-208 | sessionEvidence python validator | open Q5 | GOV:146,158 | |
| 209 | runOne `build.ps1 RunTest` | keep | B:116,1020 | R-PLT-020 |
| 211-214 | changeClasses | drop | ruling | - |
| 215-263 | variants, TFS exemption rule | keep | constitution #10 | R-CON + DC `connector-coverage` |
| 265-287 | observability registry | keep | (other area) | |
| 288-352 | docs map | correct | `.agents/30-context/*` targets vanish under Q11; remap to `docs/specs/<system>/` | DoP |
| 383-386 | entryFiles `.agents/agents.md`, copilot-instructions | keep | | |
| 400-404 | closeChecks (discrepancies.md, launch.json, pending-actions.md) | merge/drop | launch.json -> DC; others drop | |
| 412-453 | speckit gates/requiredArtefacts `.agents/commands/*` | drop | replaced by WJ/DC | |
| 454-465 | runtime net10/net481, COM interop net481-only, shared abstractions multi-targeted | keep | `TfsMigrationAgent`, `Infrastructure.TfsObjectModel` | R-PLT-025 |
| 466-598 | harness catalogs, routing, stubs, exemptFolders | drop | Q11 | |

---

## 3. Proposed entries

### `docs/specs/cli/rules.md`

```markdown
---
kind: rules
system: cli
prefix: CLI
---

### R-CLI-001: Live job data comes from the unified job stream

The CLI and TUI follow a job only through `GET /jobs/{jobId}/stream?from={seq}`, resuming from the last sequence number they saw.

- **Why:** one stream gives ordered, resumable progress, diagnostics and status.
- **Applies to:** system:cli
- **Checked by:** review
- **Source:** ADR-0020
- **Forbidden:** calls to retired per-signal follow endpoints.

### R-CLI-002: Counters come from control-plane job metrics

Counter values in CLI and TUI views come from the `JobMetrics` that the control plane serves with the job bootstrap or telemetry read, never from `ProgressEvent.Metrics`.

- **Why:** `ProgressEvent.Metrics` is empty for net10 agents, so reading it shows silent zeros.
- **Applies to:** system:cli
- **Checked by:** review
- **Source:** ADR-0020
- **Forbidden:** `ProgressEvent.Metrics` as a counter source.

### R-CLI-003: The CLI wires no in-process progress sink

CLI and TUI code receives progress only from the control plane and registers no `IProgressSink`.

- **Why:** an in-process sink bypasses the control plane and shows data no other client sees.
- **Applies to:** system:cli
- **Checked by:** review
- **Source:** ADR-0004, ADR-0020

### R-CLI-004: The CLI submits and observes; it does not migrate

Migration commands submit jobs and read their state through the control plane; the CLI holds no package write path and references no agent, control-plane or connector project.

- **Why:** keeps Source -> Files -> Target and agent-only package writes intact.
- **Applies to:** system:cli
- **Checked by:** review
- **Source:** ADR-0004, ADR-0005, ADR-0007
- **See:** R-CON (package writers), R-CON (control plane coordinates)

### R-CLI-005: Commands match the command reference

Every registered command, branch and option appears in `docs/cli-guide.md` with the behaviour it has, and `--help` text matches it.

- **Why:** operators run what the guide says.
- **Applies to:** `src/DevOpsMigrationPlatform.CLI.Migration/Program.cs`, `src/DevOpsMigrationPlatform.CLI.Migration/Settings/**`
- **Checked by:** review

### R-CLI-006: Every module counter has a progress row

Each counter group in `MigrationCounters` has a rendered row in `QueueCommand.BuildProgressRenderable`, with work items first and then identities, nodes and teams.

- **Why:** a counter with no row is invisible to the operator.
- **Applies to:** `src/DevOpsMigrationPlatform.CLI.Migration/Commands/QueueCommand.cs`
- **Checked by:** review

### R-CLI-007: Failing commands exit non-zero

A command that fails returns a non-zero exit code, and each code is listed in `docs/cli-guide.md`.

- **Why:** scripts and CI depend on the exit code.
- **Applies to:** system:cli
- **Checked by:** review

### R-CLI-008: Job kind selects the view

`queue --follow`, `manage status` and `tui` choose their view from the job `Kind` as `docs/ui-mode-contract.md` defines it, and a change to that rendering updates the contract and its tests together.

- **Why:** `queue` is a submission command, so the command name cannot choose a view.
- **Applies to:** `src/DevOpsMigrationPlatform.CLI.Migration/Commands/**`, `src/DevOpsMigrationPlatform.CLI.Migration/Views/**`
- **Checked by:** review
- **Source:** ADR-0015

### R-CLI-009: Every command has a system test

Each registered CLI command has a `SystemTest`-family test in `tests/DevOpsMigrationPlatform.CLI.Migration.Tests/Commands/` that asserts observable output.

- **Why:** commands are the operator surface, so each needs end-to-end proof.
- **Applies to:** system:cli
- **Checked by:** review
```

(R-CLI-009 is wanted but several commands lack tests: work item listed in 2.4.)

### `docs/specs/platform/rules.md`

```markdown
---
kind: rules
system: platform
prefix: PLT
---

### R-PLT-001: Every test carries a family tag and a category tag

Every test method carries its family tag (`CodeTest` or `SystemTest`) and one specific category tag, chosen from `UnitTests`, `DomainTests`, `IntegrationTests`, `SystemTest_Smoke`, `SystemTest_Simulated` and `SystemTest_Live`.

- **Why:** the build selects suites by category, so an untagged test never runs.
- **Applies to:** `tests/**/*Tests.cs`
- **Checked by:** `test:TestCategoryTaxonomyArchitectureTests.EveryTestMethod_CarriesParentFamilyAndSpecificCategory`, `test:TestCategoryTaxonomyArchitectureTests.AllTestCategoryStrings_AreCanonical`
- **See:** R-CON (Touch = Tag)

### R-PLT-002: A test's category follows what it needs

Category is set by the test's makeup: isolated with mocks is `UnitTests` (50 ms), the internal DSL is `DomainTests` (500 ms), in-process real infrastructure is `IntegrationTests` (30 s), Simulated end to end is `SystemTest_Simulated` (60 s), and live ADO or TFS is `SystemTest_Live` (300 s); a test over budget is fixed, not moved.

- **Why:** fast levels give fast feedback; slow levels are a last resort.
- **Applies to:** `tests/**`
- **Checked by:** `skill:push-tests-to-faster-levels`
- **Source:** `platform/development/definition-of-practice.json` ladder

### R-PLT-003: Only Martin designates smoke tests

`SystemTest_Smoke` is added to a test only by Martin; agents list candidates in their report.

- **Why:** the smoke set is the PR critical path and its cost is a product decision.
- **Applies to:** `tests/**`
- **Checked by:** review

### R-PLT-004: Tests are MSTest on the internal DSL

Tests use MSTest, and behavioural tests use `DevOpsMigrationPlatform.Testing.Dsl` with `CodeTest` and `DomainTests`.

- **Why:** one framework and one DSL keep tests readable and runnable by one script.
- **Applies to:** `tests/**`
- **Checked by:** review
- **Forbidden:** `.feature` files, Reqnroll packages, `[Binding]`, `[Given]`, `[When]` and `[Then]`.

### R-PLT-005: Test names state condition and result

Test classes are named `<ClassName>Tests` and methods `<MethodName>_<Condition>_<ExpectedResult>`.

- **Why:** a failing name says what broke without opening the file.
- **Applies to:** `tests/**/*Tests.cs`
- **Checked by:** review

### R-PLT-006: Assertions prove side effects

Every test asserts behaviour: an export test checks that `IPackageAccess` holds a non-empty file at the expected path, and an import test checks the `Simulated*Target` state it changed.

- **Why:** a test that cannot fail protects nothing.
- **Applies to:** `tests/**`
- **Checked by:** `skill:remove-tests-that-protect-nothing`
- **Forbidden:** `Assert.IsTrue(true)`, `count >= 0`, a lone `IsNotNull`, no assertion, `Thread.Sleep`, catch-all without re-assert.

### R-PLT-007: Missing prerequisites fail the test

A test whose prerequisite is absent calls `Assert.Fail` naming the prerequisite; committed tests carry no `[Ignore]` and no `Assert.Inconclusive`.

- **Why:** a skip reads as green and hides a broken environment.
- **Applies to:** `tests/**`
- **Checked by:** review
- **See:** docs/failing-tests-workflow.md

### R-PLT-010: Live runs use only the shared test organisations

Live runs touch only `https://dev.azure.com/nkdagility-adomt-source` and `https://dev.azure.com/nkdagility-adomt-target`, which are shared with Migration Tools.

- **Why:** a fixed allow-list stops a run reaching a customer or personal organisation.
- **Applies to:** `tests/**`, `scenarios/SystemTest-Live-*.json`
- **Checked by:** review

### R-PLT-011: Live runs authenticate with an Entra token

Live runs use an Entra ID access token for resource `499b84ac-1321-427f-aa17-267ca6975798`, from GitHub OIDC with the shared test app in CI and from `az login` locally; no PAT is used.

- **Why:** no long-lived secret is stored anywhere.
- **Applies to:** `.github/workflows/main.yml`, `tests/**`
- **Checked by:** review

### R-PLT-012: The live token stays in the test process

The token is set only on the test process, masked in CI output, fetched fresh for each run, and never written to a file, log, issue, PR or report.

- **Why:** the token grants write access to both organisations.
- **Applies to:** `.github/workflows/main.yml`, `tests/**`
- **Checked by:** review

### R-PLT-013: Live tests read the run from LIVE_RUN variables

Live tests read the token from `LIVE_RUN_TOKEN` (set by CI; locally from `az login`) and the run id from `LIVE_RUN_ID` (CI sets `ci-<run_id>-<attempt>`), and each CLI run gets its own `DEVOPS_MIGRATION_TEST_STORAGE` folder.

- **Why:** one named source for run identity and credentials.
- **Applies to:** `tests/DevOpsMigrationPlatform.CLI.Migration.Tests/TestUtilities/LiveRun/**`
- **Checked by:** review

### R-PLT-014: Each live run owns fresh projects

Every live test uses `LiveRun`, which creates and seeds `adpe2e-<run-id>-src` and `adpe2e-<run-id>-tgt`, rewrites a copy of the scenario so it contains no placeholder (`$ENV:SOURCE_*`, `$ENV:TARGET_*`, `SourceProject`, `TargetProject`) or fixed project name, then asserts and deletes. Run ids are never reused, so live runs may run in parallel.

- **Why:** shared projects make runs interfere and results unrepeatable.
- **Applies to:** `tests/DevOpsMigrationPlatform.CLI.Migration.Tests/TestUtilities/LiveRun/**`
- **Checked by:** review

### R-PLT-015: Live runs touch only their own prefix

Runs create or delete only objects whose names start with `adpe2e-` in the listed organisations; the one exception is Migration Tools' scratch pool, where ADMP may lease, clear and give back `amte2e-pool-NN` projects and write lease records in `amte2e-pool-01/amte2e-pool-leases` only through ADMT's lease protocol (one `refs/heads/lease/NN` per slot, compare-and-swap).

- **Why:** two repositories share the organisations, and neither may destroy the other's objects.
- **Applies to:** `tests/**`
- **Checked by:** review
- **Forbidden:** creating, deleting or renaming `amte2e-pool-NN` projects; touching any other `amte2e-` object.

### R-PLT-016: Cleanup deletes only this run's objects

A run deletes only `adpe2e-<run-id>-*` objects; deleted projects stay in the recycle bin until Azure DevOps Services purges them after 28 days (VS800076), and a stale sweep of `adpe2e-*` older than 24 hours runs only from Martin or the nightly job.

- **Why:** narrow deletes cannot remove another run's work.
- **Applies to:** `tests/**`, `.github/workflows/**`
- **Checked by:** review

### R-PLT-017: A live run passes only on verified target state

A live run passes when the job completes with no module in error, target counts match source after mapping, at least 3 seeded items match field by field (identities, paths, images, comments), and re-running creates no duplicates.

- **Why:** exit code 0 does not prove a correct migration.
- **Applies to:** `tests/**` tagged `SystemTest_Live`
- **Checked by:** review
- **See:** R-CON (Everything resumes)

### R-PLT-018: Live runs check the environment first

Before a live run, each organisation is reached with the token and the run's projects are confirmed; a failure reports `BLOCKED — live environment unavailable` with the cause.

- **Why:** an environment fault is not a product failure.
- **Applies to:** `tests/**`
- **Checked by:** review

### R-PLT-020: build.ps1 is the single build and test entry point

Builds and suites run through `build.ps1`: `Build`, `Install`, `Test`, `DomainTest`, `IntegrationTest`, `CodeTest`, `SystemTest_Smoke`, `SystemTest_Simulated`, `SystemTest_Live` and `RunTest "<name>"`, locally and in CI.

- **Why:** one entry point gives CI and developers identical runs.
- **Applies to:** `build.ps1`, `.github/workflows/main.yml`
- **Checked by:** `script:build.ps1`

### R-PLT-021: Every suite runs under a hard timeout

Each test suite and each test runs with a bounded timeout and leaves no process behind.

- **Why:** a hanging run blocks CI and hides failures.
- **Applies to:** `build.ps1`, `tests/**`
- **Checked by:** review

### R-PLT-022: Dependencies are pinned and scanned

NuGet versions are exact, and CI scans the change for secrets and vulnerable packages.

- **Why:** floating or vulnerable packages change the product without a commit.
- **Applies to:** `**/*.csproj`, `Directory.Packages.props`, `.github/workflows/**`
- **Checked by:** review
- **Forbidden:** floating versions.

### R-PLT-023: Every host is built and packaged by build.ps1

Each host project (CLI, control-plane host, MigrationAgent, TfsMigrationAgent) is built and packaged by `build.ps1`.

- **Why:** a host outside the script is missing from the release.
- **Applies to:** `build.ps1`
- **Checked by:** review

### R-PLT-024: Contract-surface changes carry an ADR

A pull request that changes `src/DevOpsMigrationPlatform.Abstractions*/` adds or updates an ADR under `docs/adr/` in the same change, unless the maintainer applies the override label.

- **Why:** public contracts change only by recorded decision.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions*/**`
- **Checked by:** `script:.github/workflows/governance.yml` (job `contract-adr-gate`)
- **Source:** ADR-0031

### R-PLT-025: TFS Object Model code stays in net481 projects

TFS Object Model and COM interop code lives only in net481 projects, and shared abstractions multi-target net10 and net481.

- **Why:** net10 hosts cannot load the Object Model.
- **Applies to:** `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`, `src/DevOpsMigrationPlatform.Infrastructure.TfsObjectModel/**`, `src/DevOpsMigrationPlatform.Abstractions*/**`
- **Checked by:** `build:` TargetFrameworks
- **Source:** ADR-0013, ADR-0018
```

### Constitution (R-CON, merged with the other constitution copies; IDs assigned there)

No new R-CON text from this area. Statements here merge into the existing constitution items 6, 7, 8,
10, 11 (see 2.6-2.15). Proposed check for the "Failing test first" item: `skill:fix-failing-tests` plus
DC `full-suite` below.

### `workflow.json` (proposed additions)

```json
{
  "stages": {
    "refine": { "fields": ["runtimePlacement (net10 MigrationAgent | net481 TfsMigrationAgent)", "connectorsInScope", "migrationToolsEquivalent"] },
    "plan": {
      "checks": ["skill:challenge-a-spec", "skill:make-operations-observable", "skill:cover-every-variant", "skill:check-plan-against-architecture"],
      "fields": ["capabilitySeamDecision", "allCallSitesOfChangedMembers"]
    },
    "tasks": { "checks": ["skill:check-tasks-against-architecture"] },
    "done": { "steps": ["syncWithBase", "runDoneChecks"] }
  },
  "docsMap": { "cli-command": ["docs/cli-guide.md", "docs/specs/cli/"], "tui": ["docs/tui-guide.md", "docs/ui-mode-contract.md"] }
}
```

### `done-checks.json` (proposed)

```json
[
  { "id": "build", "run": "pwsh ./build.ps1 -Mode Build", "also": "pwsh ./build.ps1 -Mode Install" },
  { "id": "full-suite", "run": ["pwsh ./build.ps1 Test", "pwsh ./build.ps1 SystemTest_Simulated", "pwsh ./build.ps1 SystemTest_Live"], "fresh": "after last change", "timeout": "hard" },
  { "id": "live-e2e", "rules": ["R-PLT-014", "R-PLT-017", "R-PLT-018"], "tfsWhen": "change touches TFS", "onUnavailable": "BLOCKED — live E2E not run" },
  { "id": "tag-every-test", "skill": "tag-every-test", "rule": "R-PLT-001" },
  { "id": "connector-coverage", "skill": "cover-every-variant", "variants": "definition-of-practice.json variants" },
  { "id": "net481", "check": "R-PLT-025 build of TfsMigrationAgent" },
  { "id": "architecture-review", "skill": "check-change-against-architecture" },
  { "id": "docs", "skill": "keep-docs-in-step-with-code" },
  { "id": "cli-launch-profile", "when": "CLI command added or changed", "check": ".vscode/launch.json has a profile for it" }
]
```

### `admp-checks` extension

Candidates only, held for Q10: `cli-launch-profile`, `connector-coverage` variants file and the
live-E2E preflight (R-PLT-018) are ADMP-specific; everything else fits generic speckit checks.

---

## 4. Merge clusters and open questions

### Merge clusters

1. **CLI data sources**: cli-tui-rules 7-10, 14-15; ui-mode-summary 16-22; DoD 40-43, 144-145; CLI AGENTS.md 3-4 -> R-CLI-001, R-CLI-002, R-CLI-003.
2. **Package write ban for CLI**: cli-tui-rules 16; cli-commands 72; CLI AGENTS.md 1, 7 -> R-CON + R-CLI-004.
3. **UI mode contract**: cli-tui-rules 34-37; ui-mode-summary (all); CLI AGENTS.md 5 -> R-CLI-008 + docs/ui-mode-contract.md.
4. **Failing test first / fresh full suite**: DoD 15-23; delivery-quality 7-10; failing-tests 10-25; test-first 16-18; completion-protocol 17-19 -> R-CON + DC `full-suite`.
5. **No stubs / three connectors**: DoD 20, 96, 104-106; delivery-quality 27-33; backlog-item-dod 16-18; DoP variants -> R-CON + DC `connector-coverage`.
6. **Assertion quality**: testing-rules 71-74; DoD 79-83; DoP extraWastePatterns -> R-PLT-006.
7. **Skip/Inconclusive ban**: testing-rules 75; DoD 18-19; failing-tests 36-37; test-first 21 -> R-PLT-007.
8. **Seam / perspectives**: DoD 54-59; test-first 14-15; change-governance 16, 50 -> R-CON + DC `architecture-review`.
9. **Commit/push**: change-governance 37-38; consent-policy permits; extensions.yml git hooks -> R-CON (never commit unless asked).
10. **Credentials**: live-test 28-31; completion-protocol 22; consent-policy does_not_permit -> R-PLT-012.

### Change-the-code work items (7)

1. Remove `AnsiProgressSink` registration in QC:89 (R-CLI-003), or rule an exception (Q2).
2. Stop reading `ProgressEvent.Metrics` for counters at QC:352, 729-731, 1236-1249, 1516-1524, 2333-2339 and TuiLogView.cs:255, 309-311 (R-CLI-002).
3. Add an exit-code table to `docs/cli-guide.md` (R-CLI-007).
4. Add missing CLI command system tests (R-CLI-009).
5. Replace `Assert.Inconclusive` at `Infrastructure.Agent.Tests/Export/WorkItemProgressStoreFactoryTests.cs:64` (R-PLT-007).
6. Land #176 `LiveRun` harness before or with R-PLT-013/014 (env vars on HEAD are still `AZDEVOPS_SYSTEM_TEST_*`).
7. Housekeeping: delete unused `Views/TelemetryPoller.cs` and unregistered `Commands/LogsCommand.cs`; fix stale doc comment TuiLogView.cs:23-27; strip Reqnroll comments in two test files.

### Open questions for Martin

1. **Live-test wording vs HEAD.** The approved-pending wording (LiveRun, `LIVE_RUN_*`, no legacy org) is not true on HEAD; the #176 branch is unmerged. Land R-PLT-010/013/014 only with #176, or keep HEAD wording until then?
2. **CLI `IProgressSink`.** `queue` registers `AnsiProgressSink` (QC:89), apparently for the local/standalone path. Remove it, or allow it for the in-process standalone run only?
3. **`prepare` command.** Help says "No job is submitted" (PRG:81) but the command streams a job (`PrepareCommand.cs:101`) and the reference says it submits. Which is intended?
4. **`discovery` and CLI references.** `discovery dependencies/inventory` run locally without the control plane, and the CLI project references `Infrastructure.Simulated` (a connector). Is local discovery an allowed exception to R-CLI-004, and is the Simulated reference allowed?
5. **Session evidence gate.** GOV `session-evidence` (ADR-0033) still requires `Logs/atdd-sessions/*.json` with `change_class`, validated by a Python script. Change classes are dropped; does speckit evidence replace this gate (drop job and schema), or does it stay without `change_class`?
6. **Windows-only tests and `RequiresLiveEnvironment`.** One test uses `Assert.Inconclusive("This test requires Windows.")`, and #141 proposes live tests that skip. Both conflict with R-PLT-007. Keep the fail-not-skip rule absolute?
7. **`nkda-tddsn-autonomous` six artefacts** (test-first rule 8). Drop in favour of `run-test-safety-net`, or keep as a done check?
8. **Vulnerability scanning and warnings-as-errors.** Only gitleaks runs in CI; no dependency vulnerability scan was found, and warnings-as-errors was not verified. Keep R-PLT-022's scan clause as a change-the-code item?
9. **ADR gate override label.** The kept ADR job's override is `class-c-approved`, and it also triggers on `.agents/10-contracts/**`, which Q11 deletes. Rename the label (for example `adr-waived`) and limit the path to `src/DevOpsMigrationPlatform.Abstractions*/`?
10. **admp-checks scope.** Which done checks are ADMP-only (launch profile, live preflight, connector variants) versus generic speckit checks?
