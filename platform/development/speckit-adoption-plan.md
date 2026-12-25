# Plan: adopting nkda-speckit in azure-devops-migration-platform (ADMP)

Status: **draft for Martin's review**. Nothing has changed in either repository yet.
Owner: MANAGER-ADMP. Changes to nkda-speckit go through the nkda-speckit session only.

## 1. Goal

ADMP stops running its own hand-built process and runs the shared nkda-speckit one, the same as
azure-devops-migration-tools (the pilot), governance-as-code and NKDAContent-Hub. What makes ADMP
different (connectors, net481/net10, the package, live E2E) stays, but it lives in the standard
places speckit reads, not in a parallel `.agents/` system.

**The outcome is one unified spec** in `docs/specs/` that defines the product, its architecture and
its seams. It is the single source of truth for people and agents alike. Drift found on the way is
fixed in the docs, or raised as a fix in the code where the docs are right and the code is wrong.

Done when:

- `specify workflow run nkda-adopt` has completed in ADMP, with the board, docs and open items moved
  across.
- The ADMP rules are in `.specify/memory/constitution.md`, `done-checks.json`, `workflow.json` and
  `docs/specs/`, each rule once.
- The ADMP-only checks run as commands that speckit calls at a set phase (§3c).
- `.agents/` holds only agent set-up, and its entry files point at `docs/specs/`.
- The retired files, scripts and CI jobs are gone, and nothing generic has been copied into ADMP.

## 2. Where things stand

- **ADMP:**
  - Spec Kit 1.1.2, with its own `superb` extension and a 296-line `extensions.yml` that hooks about
    15 custom skills into every phase.
  - 75 skill folders, a 12-rule Constitution and a separate 543-line `constitution.md`.
  - About 35 guardrail files, 5 contract catalogs, 4 agent workflow scripts, 2 hooks and 5 CI
    governance jobs.
  - A proposed `definition-of-workflow.json` and a 599-line `definition-of-practice.json` that feeds
    the nkda-engineering plugins.
- **nkda-speckit:**
  - Pins Spec Kit 1.4.1.
  - Ships `common` and `engineering-checks` (state engine, manager/worker roles, gates, blind review,
    done checks, adopt and refine workflows).
  - Its design (§12) already lists ADMP's `.agents/` skills, its hand-built extensions and its
    definition of workflow for replacement.
  - **Not built yet:** the `architecture`, `testing` and `docs` extensions that would hold the
    practice skills. Until they exist, those skills live in the nkda-engineering plugins.
- **Prior analysis:** `plugin-augmentation-assessment.md` (2026-11-13) gave a verdict per piece. This
  plan reuses it but corrects it, because it predates the speckit model and still treats Decision
  issues as live.

## 3. Mapping: what happens to each piece

### 3a. Replaced by nkda-speckit (delete from ADMP after cut-over)

| ADMP piece | Replaced by |
| --- | --- |
| `definition-of-workflow.md/.json`, and `backlog-item-workflow.md` states and gates | `workflow.json` with the shared DoW, `move-state.ps1`, overlays |
| `nkda-backlog-groom-workflow.js`, `nkda-backlog-deliver-workflow.js`, `nkda-backlog-item-prestart`, `nkda-backlog-item-create` | `manager`/`wkr` roles, `refine` and nkda-refine, `intake.ps1`, `new-item.ps1` (coming) |
| `completion-protocol.md`, `definition-of-done.md` (generic parts), `nkda-core-definition-of-done`, PR template | `done-checks.ps1`, `gate-done.ps1`, `completion-report`, `blind-review`, `open-pr.ps1` |
| Tests-first session kit (`start-session`, `end-session`, `fix`, `review`, `session-hooks`), `Logs/atdd-sessions`, the Session Evidence CI job, `50-evidence` | speckit evidence on the issue (#492 coming) and done checks |
| Repo `superb` extension and the `extensions.yml` auto-commit hooks | engineering preset and overlays (no auto-commit) |
| Copies of upstream Spec Kit and superpowers skills, commands, agents and prompts in `.agents/` | installed by `specify init` and the sync script |
| `nkda-archimprove-red-team-review` | `challenge` |
| `consent-policy.yaml` `backlog-automation` authorisation | `workflow.json` `operatorOnly`, `mergeMinConfidence` |

### 3b. Moved into the standard speckit places (ADMP content, new home)

| ADMP piece | New home |
| --- | --- |
| Constitution rules 1–6, 9 and 10, `.specify/memory/constitution.md`, `architecture-boundaries.md`, `runtime-compatibility-net10-net481.md`, domain guardrails | `.specify/memory/constitution.md` (one copy, merged and de-duplicated), with the detail in `docs/specs/rules.md` and the per-system folders |
| `seam-catalog.yaml`, `surface-catalog.yaml`, `capability-ethos-rules.md`, `surface-usage.md` | `docs/specs/seams.md` |
| `30-context/*`, `10-contracts/specs/*-contract.md` | `docs/specs/architecture.md` and one folder per system (adopt-docs plan) |
| `taxonomy-naming.md`, lexicon terms | `docs/specs/lexicon.md` |
| Build, test and live E2E commands, `live-test-environment.md`, `backlog-item-dod.md` (connectors, REST→REST and Object Model→REST proof, ADMT comparison) | `.specify/memory/done-checks.json` (real-system proof), and outcome checks per item |
| WIP limits, slices, merge method, operator-only actions | `.specify/memory/workflow.json` |
| `specs/001…039` (41 folders) | `docs/specs/` as the source of truth, mapped by the adopt-docs plan (Martin's gate) |

**Reconcile before moving (Martin, 2026-12-02).** Nothing in this table moves as it is. Every
guardrail, seam, contract and context file is reconciled first, against three questions:

1. **Is it what we still want?** Does Martin still want the rule or design, or has it been overtaken
   by a later ruling, ADR or the speckit model?
2. **Does it reflect what we have?** Is it true of the code on `main` today: types, projects, seams,
   endpoints, connectors and agent placement?
3. **Does it need rewriting into the new format?** Most of today's text is prose, spread across
   files, with rules buried inside explanation. It moves into the target format below, not copied.

**Target format (to agree first, §6 decision 7).** speckit fixes where things live (`docs/specs/`:
`lexicon.md`, `architecture.md`, `rules.md`, `seams.md`, and per system `README.md`,
`architecture.md`, `rules.md`, `contracts.md`, `behaviour.md`). It does not yet fix how a rule or a
seam is written inside those files. The format has to work for both readers:

- **A person** reads it top to bottom and understands the system, and why each rule exists, without
  opening five other files.
- **An agent** can find the one rule that applies to the paths it touched, quote it by ID, and know
  how to check it, without reading the whole file.

Proposed shape for each rule:

```markdown
### R-PKG-003: Only agents write the package

The CLI, TUI, Control Plane and hosts read the package; they never write to it.

- **Why:** one writer keeps the package deterministic and resumable.
- **Applies to:** `src/*CLI*`, `src/*ControlPlane*`, `src/*Host*`
- **Checked by:** `ArchitectureTests.OnlyAgentsReferencePackageWriter` (automatic)
- **Source:** ADR-0005; Constitution rule 2
```

- **ID:** stable, by area, so it can be quoted, linked and kept when the wording changes. It is
  never reused.
- **Title:** says the rule in a few words, and **one statement** says it in full. Explanation goes
  under Why, not in the rule.
- **Applies to:** paths or systems, so a check can work out which rules a diff touches.
- **Checked by:** a test, script or skill, or "review only". A rule with no check is visible as such.
- **Source:** the ADR or ruling it comes from, so a later ruling can find what it replaces.

Seams in `seams.md` and `contracts.md` follow the same idea: ID, owner, consumer, the interface or
endpoint, what it guarantees, and how the guarantee is tested. `architecture.md` and `behaviour.md`
stay prose for people, and link to rule and seam IDs rather than restating them.

The format is generic, so it is an **ask to the nkda-speckit session** (§5): define it once in
speckit, with a `docs-check` that validates it, rather than ADMP inventing its own. ADMP is the
first repo to fill it in.

Each file gets one verdict:

- **keep:** true and still wanted;
- **correct:** wanted, but the text is wrong against the code, so fix the text;
- **change the code:** wanted, but the code breaks it, so raise a work item;
- **drop:** no longer wanted;
- **merge:** a duplicate of another rule, so keep one copy.

Only kept and corrected text moves into `docs/specs/`, rewritten into the agreed format. Known drift to start from includes:

- the telemetry endpoints contradict ADR-0020 in four context files and in `cli-tui-rules.md`;
- `IArtefactStore` should be `IPackageAccess`;
- "23 rules" should be 30;
- the principle numbering is out of order;
- the one-seam rule is repeated in 5 files and no-stubs in 4;
- `testing-rules.md` still gives Reqnroll `[Binding]` rules;
- `contracts-index.md` is missing the orchestrator contract.

The reconcile produces a report, one row per file with the verdict and the evidence (file and line
in the code). Martin approves the report before anything moves. The "correct" verdicts change rule
text, so Martin approves their exact wording.

### 3c. Kept as ADMP commands that speckit runs at a phase

These stay in an ADMP-only Spec Kit extension (design §7a), as **commands**. Hooks and overlays run
them at the phase shown; the agent skills are generated from them. Each command reads its
repo-specific data from the spec. This depends on speckit #8 (repo commands run at a phase). It does
not depend on the parked question of whether the nkda-engineering-practice plugin becomes the one
source of practice commands: if it does, these commands are replaced by the plugin's.

| Skill | Phase | Why it stays |
| --- | --- | --- |
| `connector-coverage-check` (cover every variant) | after plan, and at done | Constitution rule 10: Simulated, ADO and TFS fully implemented |
| `nkda-observability-contract` | after spec and plan | ADMP telemetry model and the ADR-0020 worker-event channel |
| net481/net10 placement check (from prestart) | refine and plan | agent placement verified against the code |
| Test category tagging and the test ladder (`tag-every-test`, test-validity, test-promotion) | at done | Constitution rule 8, ADMP categories |
| Architecture perspectives (`nkda-archcheck-*`, plan, tasks and implementation compliance) | after plan, and at done | ADMP's five-perspective review. **This moves to the speckit `architecture` extension once that exists (§5).** |
| TDD safety net (`nkda-tddsn-*`, `nkd-tdd-assessment`) | on demand, not per item | subsystem rebuilds, not item flow |

### 3d. Retired (no replacement needed)

- Stale or duplicate copies: `source-command-*`, `nkda-core-*-architecture-compliance` commands, the
  `ralph` registry entry, `module-anatomy.md`, `90-index`.
- The routing catalog, task profiles and reading order. speckit's states and phases do the routing,
  so that layer goes once `docs/specs/` exists.
- `change-classes.yaml` and Class C consent, which are covered by `operatorOnly` and Martin's gates.
  **This needs Martin's ruling** (§6).
- `nkda-testcategory-workflow.js`, which commits per file and deletes class tags against the
  2026-11-13 ruling.
- The Python validators (`validate-agent-contracts.py`, `validate-evidence.py`) and the `pip` steps
  in `governance.yml`. They break the Python ban, and the things they validate are going.
- `plugin-augmentation-assessment.md`, superseded by this plan.

### 3e. Kept in ADMP as they are

- `docs/adr/` (35 ADRs), with the ADR-0034 worktree rule restated in `workflow.json` terms.
- Hooks `Deny-Python.ps1` and `Deny-ProductEditInMainCheckout.ps1`, plus their tests. **Candidate to
  move upstream** (§5).
- CI jobs Secret Scan and Contract Change Requires ADR, and `main.yml` (with the build-skip ruling).
- `control-notes.md`, which stays the repo's notes file.

### 3f. Board

- **Issue types:** the repo already has Bug, Product Backlog Item and Feedback, matching speckit.
- **States:** today they are labels. In speckit they become the `NKDA-STATE` field, and the labels
  are removed.
- **Open items** (2026-12-02):

  | Today (label) | Count | Likely speckit state |
  | --- | --- | --- |
  | `needs-assessment` | 16 | the first refine state (New / Refining) |
  | `ready` | 5 | Refined |
  | `blocked` | 34 | stays in its state, with `set-blocked.ps1` and a blocked reason (blocked is a tag, not a state; ruling 2026-11-16) |
  | `broken-down` | 6 | parent of a work package, with its slices as sub-issues |
  | `bug` | 1 | Bug type, so it skips Validating |
  | no state label | 2 | to be classified in the reconcile dry run |

- **Many blocked items:** 34 are blocked, mostly on Decision issues raised before the
  questions-not-issues ruling. The `nkda-adopt` reconcile dry run (Martin's gate) gives each one its
  real state. Questions go to Martin in chat, and the old Decision issues are closed.

## 4. Order of work

Each step is one work package with its own branch and PR (ADR-0034). The steps run in this order
because each depends on the one before.

1. **Freeze and drain.**
   - Finish or park this repo's in-flight workers (including the preview-organisation removal work, #142 and
     #176) before the board changes underneath them.
   - Record what is parked.
2. **Install (step 0 of the adoption guide).**
   - Upgrade Spec Kit 1.1.2 → 1.4.1 with `specify init --here --integration <agent> --script ps`.
   - Add the `bugfix` and `assess` workflows.
   - Run `sync-to-repo.ps1 -Target` against ADMP. the nkda-speckit session runs the sync.
   - Remove the repo `superb` extension and the `extensions.yml` auto-commit hooks in the same PR.
3. **Reconcile (§3b).**
   - Agree the rule and seam format with Martin and the nkda-speckit session, and try it on one area
     (for example the package rules) before the rest.
   - Reconcile every guardrail, seam, contract, context file and both constitutions against the code
     on `main` and against Martin's rulings.
   - Martin approves the report. "Change the code" verdicts become work items.
4. **Settings.**
   - Write `workflow.json`, `done-checks.json` and the merged `constitution.md` from the reconciled
     text only.
   - Martin approves the constitution wording.
5. **ADMP extension.**
   - Create `.specify/extensions/admp-checks` holding the §3c skills, each reading its data from the
     constitution or `docs/specs/`.
   - Wire them into the overlay phases.
   - Retire `definition-of-practice.json` here, once its data has moved.
6. **Run `nkda-adopt`.**
   - Board set-up.
   - Docs plan (`specs/` and `.agents/30-context` → `docs/specs/`). Martin's gate.
   - Reconcile dry run of the open issues. Martin's gate.
   - Apply, carry over, then the check with one manager pass.
7. **Strip.**
   - Delete everything in §3a and §3d.
   - Cut `.agents/` to agent set-up.
   - Point the root agent entry files at `docs/specs/`, and drop the Spec Kit feature pointer.
   - Remove the governance CI jobs that no longer apply.
8. **Prove it.**
   - Take one real item, for example #220 or a slice of #176, through the whole speckit flow,
     including the live E2E done check.
   - Write a retro to nkda-speckit `feedback/`.

## 5. What the nkda-speckit session is asked for

| Ask | Why |
| --- | --- |
| A standard format for rules and seams in `docs/specs/` (ID, statement, why, applies-to paths, checked-by, source), with `docs-check` validating it | the reconcile (§3b) rewrites everything into it, and every repo needs it to stay readable by people and agents |
| A per-repo extension hook: a documented way for a repo extension's skills to run at overlay phases (after spec, after plan, at done) | §3c needs it, and the design names §7a but no phase hook exists |
| Build the `architecture` and `testing` extensions, using ADMP's five-perspective and test-ladder skills as the starting input | otherwise ADMP keeps generic skills locally and they drift |
| Upstream the `Deny-Python` hook and the main-checkout edit block as opt-in `guard` settings | both are generic, and Martin's rules apply in every repo |
| Correct `repo-settings.md`, which still lists ADMP as "Outcome Done before merge" | the work-package model changed that |
| A real-system check that supports two proofs per item (REST→REST and Object Model→REST) | ADMP's DoW needs both |

Now on the nkda-speckit backlog: #15–#18 (docs format, lint, `spec-find`, `spec-sweep`, adopt-docs
rewrite mode), #19 (opt-in hooks), #20 (two real-system proofs; it may already be possible in
`done-checks.json`), and #8 (repo commands at a phase, plus the architecture and testing extensions).
The `repo-settings.md` entry for ADMP is fixed on nkda-speckit `main` (63a6a8b, not pushed).

## 6. Martin's rulings (2026-12-02)

1. **Constitution:** merge all three copies into one `.specify/memory/constitution.md`, reconciled,
   in the rule format with `R-CON-*` IDs. The root agent entry files keep only titles, IDs and a
   pointer.
2. **Change classes:** drop change classes and Class C consent; speckit's gates and `operatorOnly`
   cover consent. Keep the CI job that needs an ADR (or `class-c-approved`) for contract and
   abstraction changes.
3. **Old feature specs:** mine `specs/001…039` for what is still true and proven into `docs/specs/`,
   then archive the folders. They stop being a source of truth.
4. **General practice commands:** keep them in `admp-checks` as a stopgap, corrected during the
   reconcile, and delete them the day speckit's architecture and testing extensions ship. Martin
   accepts the drift risk until then.
5. **Positive-only docs:** keep a short ban list ("Forbidden:" on rules and seams, "Not:" in the
   lexicon for retired names). Everything else is stated positively.
6. **Rewrite, not `git mv`:** every entry is rewritten into the format from reconciled text. History
   is kept in the reconcile report and the old files' git history. This changes adoption step 2 for
   ADMP.
7. **Format:** agreed as in `spec-format-proposal.md`, defined once in speckit (#15). The package area
   is done first to settle the format.
8. **Timing:** start alongside PR #227 (plan and reconcile now); switch the board only once #227 has
   merged.
9. **Systems:** start with seven: package (PKG), control-plane (CP), agent (AGT), connectors (CNX),
   modules (MOD), cli (CLI), platform (PLT).
10. **Rules with no automatic check:** allowed, but ratcheted. The lint fails if their count rises
    without Martin's approval, and each constitution rule gets an automatic check or an item to
    build one.
11. **Behaviour entries:** a named proving test is required. Unproven behaviour becomes a backlog
    item, not a claim in the spec.
12. **Drift sweep:** one system a week in rotation, plus a full sweep before each release.
13. **Size limits:** the lint warns at 80% and fails at 100%, overridable per repo only with Martin's
    approval. A file over the limit is split by topic inside the same system folder. File size never
    changes the system list.
14. **Reconcile all at once:** the whole reconcile is done in one go, not area by area over weeks.
    The old files are deleted in the same change, so there is never a pointer phase or a second copy.
15. **References:** bare IDs only, in entries, code and tests.