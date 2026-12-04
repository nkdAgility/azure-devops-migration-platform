# Reconcile report for #228: one product spec in `docs/specs/`

Status: **for Martin's approval**. No rule text or code has changed. The area files beside this one
hold every statement: its source file:line, its verdict, evidence read in the code on `main`
(eac8007b), the target ID and the proposed wording in the agreed entry format.

## Totals

| Area | File | Statements | Keep | Correct | Change code | Drop | Merge |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Package (pilot) | `pkg.md` | 145 | 32 | 35 | 2 | 18 | 58 |
| Constitution, core, lexicon, systems | `con-core.md` | 426 | 96 | 40 | 11 | 129 | 150 |
| Control plane, telemetry, security | `cp.md` | 159 | 56 | 29 | 7 | 36 | 31 |
| Agent and modules | `agt-mod.md` | 263 | 45 | 47 | 7 | 34 | 130 |
| Connectors, work items, config | `cnx.md` | 226 | 90 | 43 | 10 | 25 | 58 |
| CLI, platform, workflow | `cli-plt-workflow.md` | 420 | 46 | 33 | 7 | 180 | 154 |
| **Guardrails, contracts, context** | | **1,639** | **365** | **227** | **44** | **422** | **581** |

Old feature specs (`specs/`, 44 folders, about 960 requirements):

| File | Folders | Proven (B- entries) | Backlog items | New rules | Dropped |
| --- | --- | --- | --- | --- | --- |
| `specs-a.md` | 001 … 020 (22) | ~102 → 58 entries | 24 | 4 | ~250 |
| `specs-b.md` | 021.1 … 039 (22) | ~100 → 60 entries | 24 | 6 | ~433 |

Counts were tallied per file by hand and may be off by a few.

## Known limits of this draft

- **IDs are provisional.** Areas numbered independently, so `R-PLT-*` (cp and cli-plt-workflow) and
  `R-ALL-*` (cp and con-core) clash. They are renumbered once, when `docs/specs/` is written.
- **Proving tests** in `specs-b.md` were matched by Class.Method name against the test index, not
  opened. `specs-a.md` checked each class's public methods.
- **Constitution copies:** four, not three: `CLAUDE.md`, `AGENTS.md`, `.agents/agents.md`,
  `.github/copilot-instructions.md`. Rules 11 (commit/push) and 12 (stop and ask) drop as process.

## Drift found in the code (headline)

- **ADR-0020:** `POST /agents/lease/{leaseId}/heartbeat`, `GET /jobs/{id}/progress`, `/diagnostics`
  and `/telemetry` still exist beside `POST /workers/{workerId}/events`; four context files describe
  routes that are gone.
- **Constitution 10 (three connectors):** 64 `#if !NET481` blocks in 26 files; TFS capability
  provider always false; TFS identity and board adapters return empty; no TFS comments, team target,
  embedded images or discovery.
- **Package:** nothing writes `manifest.json` though `PackageValidator` requires it; Azure Blob store
  project is empty; `IArtefactStore`/`IStateStore` are internal (docs name them as the surface).
- **CLI:** references `Abstractions.Agent` and `Infrastructure.Simulated`; registers an
  `IProgressSink`; `LogsCommand` never registered; errors path differs from the orchestrator's.
- **Control plane:** lease expiry and reclaim not built; no PostgreSQL store; `.Result` in
  `JobStreamController`; config payload not encrypted; `new VssConnection` outside the factory.
- **Modules:** extension tiers (Default/Mandatory/Optional) not built; `WorkItemOptions` binds a
  legacy section; field-transform failure rules in the contract only.
- **Renamed types the docs still use:** `JobPlanExecutor` → `IJobPlanOrchestrator`,
  `IWorkItemsImportOrchestrator` → `IWorkItemsOrchestrator`, `IMigrationMetrics` → `IPlatformMetrics`.

All 44 "change the code" verdicts plus the ~48 spec backlog items become backlog items on approval.

## Questions for Martin

Grouped; each area file lists its own in full with evidence.

**Scope and systems**
1. Modules live inside `Infrastructure.Agent`. Accept folder carve-outs in `systems.md` for MOD,
   merge MOD into AGT, or move modules to their own project?
2. Checkpointing services live in `Infrastructure.Agent`: keep S-PKG-002 under package, or agent?
3. Should B- entries go in `behaviour.md` (format) — both specs agents used `behaviours.md`?
4. Archived `specs/` folders: delete in the same change (ruling Q11) — confirm no archive path.

**Connectors (Constitution 10)**
5. TFS gaps (identity, boards, comments, teams, images, discovery): build them, or record
   per-capability API exemptions in an ADR?
6. The 64 `#if !NET481` guards: one work item to remove them, or per capability?

**Telemetry and control plane**
7. Which non-unified endpoints may stay (`/jobs/{id}/stream`, `/bootstrap`, lease heartbeat)? Must
   the heartbeat move onto the worker-event channel?
8. Lease expiry and reclaim: work item now?
9. Config payload: encrypt end to end, or rule "stored opaque, never read or logged"?
10. Customer data to the control plane: two files conflict; the code forwards all logs. Which holds?
11. Classification filter covers logs only: extend to traces and metrics?
12. Cloud pieces (azd, Container Apps, KEDA, Key Vault, entitlements): backlog or drop?
13. PostgreSQL via EF Core store: backlog or drop the rule?

**Package**
14. 260-character path rule: drop, or recast as a zip-portability limit with a check?
15. `manifest.json`: should export write it, with which fields?
16. Azure Blob store: build or delete the empty project?
17. Amend ADR-0016 to list the verbs added since; keep the regex enforcement test?

**Modules and agent**
18. Extension tiers: build, or drop and keep the as-built rule?
19. Validate phase: backlog phase, or only per-module pre-flight?
20. Field-transform failure behaviour: build or drop from the contract?
21. Unresolved identities: fail import or not (two statements conflict)?
22. Modules have `DependsOn` in code; the old spec says config orders them. Drop the old statement?
23. `MaxGracefulFailures`: backlog or drop with the rest of 029?

**CLI and platform**
24. CLI project references: remove them, or change the topology rule? Add a build-time test?
25. `AnsiProgressSink`: remove, or allow for the standalone run?
26. Does `prepare` submit a job (help says no, code streams one)?
27. Errors file: `.migration/errors.json` or `<package root>/errors.json`?
28. Strict mocks (73 files loose): enforce or drop?
29. Fail-not-skip: absolute, given the Windows-only test and #141's proposed live-test skip?
30. Live-test wording from #176: land only with #176 (it is not true on `main` yet)?
31. Session-evidence CI gate (Python validator): drop? Rename `class-c-approved` on the ADR job?
32. Duplicate config section path: is a logged error enough, or must schema generation fail?
33. R-PKG-501 (packages holding credentials are access-restricted): accept with no enforcement?

**Format points from the pilot**
34. May `build:` carry free text? May rules (not only seams) carry a "Forbidden:" bullet?
