# docs/specs/: what needs Martin

All six parts, the root rules, `systems.md` and the lexicon are written in `docs/specs/`. The check
(`spec-check.ps1`) is clean: 34 files, 339 entries; every ID resolves, every cited test, type and
path exists, every file is within its limits. 21,006 words replace 37,372 in `.agents/` contracts,
guardrails and context, plus the old `specs/` folders. Nothing is committed; the old files are not
deleted yet.

| Part | Rules | Seams | Behaviours |
| --- | ---: | ---: | ---: |
| package | 21 | 2 | 4 |
| control plane | 7 | 4 | 9 |
| agent (with modules) | 45 | 14 | 78 |
| connectors | 30 | 3 | 26 |
| cli | 13 | 0 | 18 |
| platform | 24 | 0 | 8 |
| root, cross-system | 23 | 0 | 0 |
| constitution (draft) | 10 | 0 | 0 |

## 1. Constitution wording (draft: `docs/specs/_drafts/constitution.md`)

Each rule's new text sits beside today's text in the draft. Meaning changes:

- **R-CON-002:** "hosts" removed from the read-only list; the agent hosts write the package.
- **R-CON-007:** the "fresh full-suite evidence" clause moves to the done checks (process).
- **R-CON-008:** covers every test, not only touched files, because that is what the test checks.
- **R-CON-009:** the lease heartbeat is allowed beside the worker-event channel (Q7).
- **R-CON-010:** adds the TFS Object Model exemption, one ADR per capability (ruling 2026-11-13).
- Rules 11 (commit and push) and 12 (stop and ask) move to the process files.

## 2. Rule and ADR wording that changes meaning

- **Q7, ADR-0020:** the kept read endpoints and the S-CP-001 Forbidden line.
- **Q17, ADR-0016:** amend it to list the verbs added since (index, native database, lock, reset).
- **Q19, ADR-0021:** its "already implemented" status line is wrong; Validate is not built.
- **Q31, ADR-0033:** marked superseded; the `class-c-approved` label name stays (R-PLT-006).
- **R-PLT-014 (Q28):** strict mocks for new and touched tests only.
- **R-PLT-016 (Q29):** fail-not-skip, with the three-condition live-test exception.
- **R-PLT-018, 021, 022:** live-environment rules keep today's wording; #176's lands with #176.
- **R-CP-003 (Q9):** the job payload is opaque; "encrypted" is removed.
- **R-CP-004 (Q10):** the diagnostics stream carries customer data.
- **R-CP-005 (Q13):** a single instance; state is lost on restart.
- **R-CP-007:** cites ADR-0018 as its source; no ADR states this rule.
- **S-CP-001/G5:** "logged when finally dropped" replaces "no silent loss".
- **S-CP-002/G4:** unauthenticated callers get 403; Development skips the check.
- **R-ALL-001:** merges the `$ENV:` token rule (Q33) with the old secrets rules.
- **R-AGT-005:** orchestrators are "registered in DI", not "singleton" (the code mixes lifetimes).
- **R-AGT-012 (Q18):** "Required entries have no enable switch" replaces the extension tiers.
- **R-AGT-035 (Q21):** unresolved identities warn and fall back; they do not block import.
- **R-AGT-036 (Q20):** a field-transform failure halts the import.
- **B-AGT-013:** import runs Prepare unless the phase record marks it complete.
- **S-AGT-014:** identity mapping has more consumers than the orchestrator.
- **R-CLI-007:** only structural schema checks run before submission (connectivity is the agent's).
- **R-CNX-001:** Forbidden now bans adding to the known TFS gaps; S-CNX-002 states TFS declares none.
- **R-CNX-006:** retries state no number (the test proves 3; the old spec said 8).
- **R-CNX-013:** adds the SchemaGenerator exception to "never reference net481".
- **R-CNX-026:** TFS accepts an access token as well as Windows sign-in (the code builds both).

## 3. Rulings outside the 34 questions

Ruled 2026-12-04 ("accept all four"):

1. The `/progress` and `/diagnostics` follow streams are removed (backlog); S-CP-002 lists them
   until then.
2. Live-test cleanup deletes work items and does not purge the recycle bin until a live run proves
   the purge works.
3. On TFS, comments are each revision's History entries, exported as comments (#217).
4. Branching on the environment name is allowed only in a host's startup code (R-ALL-013).

## 4. Backlog items (raised on approval)

**Bugs**
- Operators are pointed at `errors.json` in the package root; it is written to
  `.migration/errors.json` (`QueueCommand.cs:244,314,334,345`, `JobPlanOrchestrator.cs:1112`).
- `prepare` help says no job is submitted; it submits one (`Program.cs:81`).
- Export buffers attachments whole as `byte[]` (`WorkItemExportOrchestrator.cs:1058`), against R-PKG-012.
- Nothing stops Import when Prepare readiness is ChangesRequired.
- `Assert.Inconclusive` at `WorkItemProgressStoreFactoryTests.cs:64`.
- `.Result` in `JobStreamController.cs:119,150`.

**Features (your choices)**
- Lease expiry and reclaim (Q8).
- Hosted deployment: azd, Container Apps, KEDA, Key Vault and a durable job store (Q12, Q13).
- Export writes `manifest.json`; import checks its version (Q15). Wire in or delete `PackageValidator`.
- Validate phase (Q19). `MaxGracefulFailures` (Q23).
- TFS capabilities as far as the Object Model allows: teams, boards, comments, embedded images,
  identity lookup, capability declarations, repo discovery (Q5, Q6; #157, #158, #171, #172,
  #215 to #219).
- Filter customer-classified span tags and metric dimensions (Q11).

**Code clean-up**
- Remove the CLI's `Abstractions.Agent` and `Infrastructure.Simulated` references; topology test (Q24).
- Remove `AnsiProgressSink` (Q25); stop reading `ProgressEvent.Metrics` for counters.
- `new VssConnection` outside the factory (two TFS providers).
- Teams extensions read shared options (R-AGT-016); `WorkItemOptions` binds a legacy section.
- One constant for the `http://localhost:5100` fallback; stale comments (`IArtefactStore`,
  `AzureBlobArtefactStore`, `capabilities=tfs`, export-only on net481).
- Delete `TelemetryPoller`; register or delete `LogsCommand`.
- 41 settable options properties; Options should be `init`-only.

**Checks to build** (so review-only rules get a test)
- Strict-mock ratchet (Q28); analyser for `.Result`/`.Wait()`; no `ToList`/`OrderBy` on package
  enumeration; csproj target-framework test; route inventory for S-CP-001; TFS agent spawned once.
- Move the ADR gate's path filter to `docs/specs/**/contracts.md` and `seams.md` (Q31): without it,
  seam changes stop needing an ADR.
- Dependency vulnerability scan in CI.

## 5. Known overlaps left in place

- Project topology is split across R-ALL-007, R-CLI-004, R-CP-001 and R-CNX-013.
- R-ALL-013 overlaps R-CNX-022 (options binding); R-ALL-015 overlaps R-CNX-030 (upgraders).
- The lexicon has 69 terms; if the 40-entry limit counts terms, it splits in two.
