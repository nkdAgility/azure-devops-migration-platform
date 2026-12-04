# Proposal: format for the unified product spec in `docs/specs/`

Status: **draft for Martin's review**. This is a companion to `speckit-adoption-plan.md` §3b.
Nothing has changed in either repository.

## What shapes the design

- **`docs-check.ps1` works only at system level.**
  - It reads `docs/specs/systems.md` (`- <system>: <paths>`). If a diff touches a system, the item
    must name an updated doc under `docs/specs/{system}/`, or carry an approved waiver.
  - It knows nothing about entries, IDs, links or format.
- **`adopt-docs` plans whole-file `git mv` moves,** while the reconcile rewrites entry by entry (Q6).
- **No repo has a `docs/specs/` yet.** ADMP is first, and speckit's `extensions/docs/` is not built.
- **`systems.md` is missing from the speckit docs layout tree,** although `docs-check` requires it.
- **ADMP's sources are about 4,500 lines,** with one concern often in 3–4 places. Package access, for
  example, is in `package-rules.md`, `package-boundary-contract.md`, `seam-catalog.yaml` and
  `surface-catalog.yaml`.

## 1. Format

### Principles for every entry

| Concern | Decision |
| --- | --- |
| Entry shape | `### <ID>: <Title>`, then one statement paragraph, then fixed labelled bullets. There is no YAML per entry: the bullets are the metadata, readable by a person and parseable by a script. |
| IDs | `<Kind>-<AREA>-<NNN>`. Kinds: `R` rule, `S` seam, `B` behaviour. `AREA` is the system prefix, `CON` for the constitution or `ALL` for cross-system. Numbers are never reused; the ID survives rewording and moving file. |
| References | By bare ID (`R-PKG-003`), never a heading link, so retitling doesn't break them. `docs-check` resolves every ID to exactly one definition. |
| ADR and ruling links | `ADR-0016` (resolved to `docs/adr/0016-*.md`), `ruling 2026-11-13`, `#220`. |
| File front matter | Three keys only: `kind`, `system` (name or `all`), `prefix`. |
| Applies to | `system:<name>` (through `systems.md`) or repo-relative globs. Prefer the system. Every glob must match at least one file. |
| Checked by | Typed: `test:<Class.Method>`, `script:<path>`, `build:<project reference or analyser>`, `skill:<name>`, or `review`. `review` means only the blind reviewer checks it, and it is reported. |
| Tense | Present, as built. No history, no plans. |

### Rule (`rules.md`, `{system}/rules.md`, constitution)

```markdown
### R-PKG-003: Runtime code reaches the package only through IPackageAccess

Modules, orchestrators, workers, checkpointing and package-backed logging read and write the
package through `IPackageAccess`; they never route over `IArtefactStore`, `IStateStore` or raw paths.

- **Why:** one boundary keeps package routing deterministic and resumable.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure.Agent/**`, `src/DevOpsMigrationPlatform.MigrationAgent/**`, `src/DevOpsMigrationPlatform.TfsMigrationAgent/**`
- **Checked by:** `test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis`
- **Source:** ADR-0016
- **See:** S-PKG-001
```

- Why is one sentence. Anything longer belongs in an ADR.
- There is no severity field: every rule blocks. Advice is not a rule, and goes in the guides.

### Seam (full entry in the owner's `contracts.md`; `seams.md` is a checked index table)

```markdown
### S-PKG-001: Package access

The one caller-facing way for runtime code to read and write the package.

- **Owner:** system:package, `src/DevOpsMigrationPlatform.Abstractions.Storage/IPackageAccess.cs`
- **Consumers:** system:agent (modules, orchestrators, workers, checkpointing)
- **Kind:** in-process interface (or `http`, `file-format`, `event`)
- **Surface:** `IPackageAccess`, `IPackageContentAddress`, `PackageContentContext`, `PackageMetaContext`, `PackageLogContext`
- **Guarantees:**
  1. Callers supply only a module-owned relative suffix; the boundary owns prefixes, metadata and log routing.
  2. `.migration/runs/<runId>/` is audit only and is never used to resume.
  3. Delete is not on the caller-facing surface.
- **Forbidden:** a second caller-facing package abstraction; package-root paths built in runtime flow code.
- **Checked by:** `test:PackageRuntimeBoundaryEnforcementTests.RuntimePackageFacingPaths_DoNotUseDirectStoreReadWriteApis`
- **Source:** ADR-0016, ADR-0025
```

- A guarantee is cited as `S-PKG-001/G2`.
- For `http` seams, Surface is a table of verb, route, request and response. Example: the ADR-0020
  channel, `POST /workers/{workerId}/events`.
- Owner names a file, so a diff that touches that file must touch the entry.

### System README (fixed sections, at most 60 lines)

The README has front matter, then **Is**, **Does**, **Does not**, **Owns seams**, **Consumes** and
**Read next**. Source paths live only in `systems.md`.

### System architecture (prose for people, at most 150 lines)

- **Fixed headings:** Parts (table), How it flows (one diagram and up to ten sentences), Constraints
  (IDs and titles only), Decisions (ADR numbers).
- **It states no rule.** A sentence that says "must" or "never" is a rule and moves to `rules.md`.

### Behaviour (`{system}/behaviour.md`, as built and proven)

```markdown
### B-PKG-004: Export resumes from the project cursor

Re-running export after an interruption skips completed work using the project-scoped cursor,
then the org cursor, then the package cursor.

- **Proven by:** `test:<Class.Method>`
- **Seams:** S-PKG-001/G2
- **Rules:** R-ALL-005
```

There is no entry without a proving test. Behaviour that is unproven is a board item, not spec.

### Lexicon terms

```markdown
- **Package:** the filesystem folder that export writes and import reads; the source of truth.
  - **Not:** artefact store, archive, bundle.
  - **In code:** `IPackageAccess`, `.migration/`
```

- `Not:` lists banned synonyms, which are linted across `docs/specs/`.
- `In code:` names must exist in source.
- A repo never redefines a shared speckit term.

## 2. Discoverability for agents

| Mechanism | What it does | Provided by |
| --- | --- | --- |
| `systems.md` | Maps path to system to folder, and carries the prefix: `- package (PKG): src/..., tests/...` | speckit format, repo fills in |
| `spec-find.ps1` | The lookup: `-Path <files>`, `-Diff <base>`, `-Id`, `-Term` or `-System` prints only the matching rules, seams and terms | speckit |
| No committed index | Parsing on the fly; a generated index would itself drift and conflict across worker branches | — |
| Agent entry files | Cut to the constitution rules, "run `spec-find -Path` before editing" and "cite rule IDs in the completion report" | speckit template; wording approved by Martin |
| Workflow phases | At refine and plan, `spec-find` writes "Rules and seams in scope" into the item. At done, `spec-find -Diff` gives the blind reviewer exactly the touched entries. | speckit overlays |
| Code to spec | Comments and test names may cite IDs; an unknown or retired ID in `src/` or `tests/` fails | speckit |

## 3. Size control

| Control | Default (in `workflow.json`) |
| --- | --- |
| Statement | at most 2 sentences |
| Why | 1 sentence; more means an ADR |
| Entry | at most 15 lines (25 for seams) |
| File | at most 300 lines or 40 entries; warn at 80%, fail at 100% |
| README / architecture | at most 60 / 150 lines |
| Splitting | Root `rules.md` holds only rules that span 2+ systems. A file over the limit is split by topic inside the same system folder (for example `package/rules-cursors.md`). File size never changes the system list (ruling 2026-12-02). |

**Never in the spec:**
- history;
- rationale longer than one line (ADR);
- feature narrative (item or PR);
- how-to (guides);
- process rules (`workflow.json`);
- plans or TODOs (board);
- code samples over 5 lines;
- dates and status.

The lint warns on "previously", "legacy", "will", "planned" and "TODO".

**One rule, one home:**
- A rule lives in the narrowest scope: system, then root, then constitution.
- Everything else cites its ID.
- Duplicate IDs fail, and near-identical statements warn.

**Retirement:**
- Delete the entry.
- Add one line to `docs/specs/retired.md`, for example `R-PKG-007: merged into R-PKG-003`. That file
  makes "never reused" checkable and gives stale references a useful error.

## 4. Reconciliation

### One-off

- **Unit of verdict:** one row per **statement**, with a summary line per file. One file holds many
  statements with different verdicts; `package-rules.md` has about 20.
- **Report:** one per area, approved through speckit's approval fingerprint, so the approved wording
  can't change afterwards. Columns: source file:line, statement as found, verdict (keep / correct /
  change the code / drop / merge), evidence (code file:line, ADR or ruling), target ID and file,
  proposed wording, work item.
- **Each report also carries:** a coverage table for every source file, the merge clusters, and the
  open questions.

**Order within one run.** The whole reconcile is done at once, not area by area over weeks
(ruling 2026-12-02). The order below is only the sequence inside that run; package goes first to
settle the format.

1. Systems list and lexicon. Everything else is written in these terms.
2. Package, as the pilot: good ADRs, enforcement tests and known drift. Agree the format on real
   text here.
3. Both constitutions → `R-CON-*`.
4. Seam and surface catalogs, plus the 14 contract specs → `contracts.md` and `seams.md`.
5. System by system: control plane and telemetry (ADR-0020 drift), agent runtime and net481,
   connectors, modules and work items, CLI and TUI.
6. `30-context` → README and architecture prose.
7. `specs/001…039` → behaviour entries, only where a test proves them; the rest is archived.
8. Workflow guardrails, mostly dropped because speckit replaces them.

The old files are deleted in the same change that adds `docs/specs/`, so there is never a pointer
phase or a second copy (ruling 2026-12-02).

### Ongoing: what the lint (`docs-check` or a new `spec-lint`) validates

| Check | Fails when |
| --- | --- |
| Format | The entry shape is wrong, a required bullet is missing, front matter is missing, or a size limit is exceeded |
| IDs | An ID is duplicated, reused from `retired.md`, unknown where referenced (spec, `src/`, `tests/`), or has an unknown prefix |
| Links | An ADR has no file, or a `seams.md` row has no definition (or the reverse) |
| Paths | An `Applies to` glob or `Owner` file matches nothing, a `systems.md` path does not exist, or a project belongs to no system |
| Checks | A `test:` method or `script:` path is not found, so deleting or renaming an enforcing test fails |
| Names | A backticked type in an entry is not found in source. This would have caught `IArtefactStore`. Warn first, then fail. |
| Unchecked rules | `review`-only rules are listed, and fail only if their count rises without an approved waiver |
| Per diff | A system is touched with no doc update or waiver (today), or a seam's Owner file is touched without the seam entry (new) |

**How a code change that breaks a rule is caught:**
1. The rule's `test:` or `build:` check fails in the done checks.
2. For `review` rules, the blind reviewer gets the `spec-find -Diff` entries and reports each as
   held or broken.
3. The completion report lists the in-scope IDs.

**Drift sweep:** a `spec-sweep`, per system, on a cadence Martin sets.
- It re-runs the lint.
- An agent audits each `review` rule and each seam guarantee against the code.
- Each finding is filed as a Bug, with one of the same five verdicts.

## 5. Asks for the nkda-speckit session

Now on the nkda-speckit backlog: #15 (format, lint, `systems.md`, `retired.md`, `specLimits`,
templates), #16 (`spec-find`), #17 (`spec-sweep`), #18 (`adopt-docs` rewrite mode). Items 2 and 10
below are fixed or covered there.

**Open conflicts, held for Martin's ruling:**

- **Positive-only docs: ruled.**
  - A short ban list is kept: "Forbidden:" lines on rules and seams, and "Not:" lines in the lexicon
    for retired names.
  - Everything else is positive. The README "Does not" field is dropped.
- **Q6 (rewrite rather than `git mv`)** changes the approved adoption step 2.

1. Publish this format as a speckit spec file (`spec/docs-format.md`).
2. Add `systems.md` and `retired.md` to the docs layout, with a prefix on each `systems.md` line.
   The `docs-check` regex has to change to suit.
3. Add the lint checks in §4 (extend `docs-check` or add `spec-lint`), run in the done checks and CI.
4. Ship `spec-find.ps1`, wired into the refine, plan and done overlays and into `blind-review`.
5. Ship `spec-sweep`.
6. Ship templates for the nine file kinds and for agent entry files.
7. Add a rewrite mode to `adopt-docs`, with the reconcile report template and the approval binding.
8. Add `specLimits` to `workflow.json`.
9. Define how `constitution.md` relates to `rules.md` (Q3).
10. Fix the duplicated line in `adopting-a-repo.md` step 2.
11. Build `extensions/docs/` as the home for items 3–7.

## Martin's rulings (2026-12-02)

| # | Question | Ruling |
| --- | --- | --- |
| Q1 | How do entries refer to each other? | Bare IDs only, in entries, code and tests. |
| Q2 | Where does a seam's full entry live? | In the owning system's `contracts.md`. `seams.md` is a checked one-row-per-seam index; a seam with no single owner lives there in full. |
| Q3 | Where do the constitution rules live? | One `.specify/memory/constitution.md`, merged from all three copies, with `R-CON-*` IDs. The root agent entry files keep titles, IDs and a pointer. |
| Q4 | Is the reconcile verdict given per statement or per file? | **Not yet ruled.** Recommended: per statement, with a summary per file. |
| Q5 | ADMP's systems? | Seven: package (PKG), control-plane (CP), agent (AGT), connectors (CNX), modules (MOD), cli (CLI), platform (PLT). File size never changes this list. |
| Q6 | `git mv` or rewrite? | Rewrite into the format. History is in the reconcile report and the old files' git history. |
| Q7 | May a rule have no automatic check? | Yes, but ratcheted: the count can't rise without Martin's approval. Each constitution rule gets a check, or an item to build one. |
| Q8 | Drift sweep cadence? | One system a week in rotation, plus a full sweep before each release. |
| Q9 | Are size limits hard? | Warn at 80%, fail at 100%, overridable per repo only with Martin's approval. An oversized file is split by topic inside its system folder. |
| Q10 | Do behaviour entries need a proving test? | Yes. Unproven behaviour becomes a backlog item. |
| Q11 | What happens to the old files? | The whole reconcile is done at once, and the old files are deleted in the same change. There is no pointer phase. |