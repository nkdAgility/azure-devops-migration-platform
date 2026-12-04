---
name: end-session
description: Verifies all gates have passed, finalises the session log, and signals readiness to commit.
---

# Skill: End Session

Use this skill after the Reviewer Agent has returned `"verdict": "Approved"` **and** Phase 5 (Documentation Sync) is complete.

## Steps

1. **Verify all gates are clear:**
   - Reviewer Agent output: `"verdict": "Approved"`.
   - All DSL behavioural tests passing.
   - All unit tests passing.
   - No TODOs in production code paths.
   - **Documentation sync gate** (check EACH item before proceeding):
     - [ ] All items in `specs/<feature>/discrepancies.md` are marked `Resolved` or `N/A`
     - [ ] Every doc-task (e.g. `T0xx`) in `specs/<feature>/tasks.md` that names a `/docs/*.md` file is marked `[x]`
     - [ ] Every doc-task that names a `docs/specs/**/*.md` file is marked `[x]`
     - [ ] If a new CLI command was added: `docs/cli-guide.md` Commands table updated; `.vscode/launch.json` entry exists
     - [ ] If a new config field was added: `docs/configuration-reference.md` updated
     - [ ] If a new source/target type was added: `docs/capabilities-guide.md` updated; `docs/specs/control-plane/behaviour.md` updated
     - [ ] If package layout changed: `docs/specs/package/README.md` updated; `docs/specs/package/contracts.md` updated
     - [ ] If a new module abstraction or interface was added: `docs/module-development-guide.md` updated; `docs/architecture.md` updated
     - [ ] If checkpointing behaviour changed: `docs/specs/package/README.md` updated
     - [ ] `analysis/pending-actions.md` reviewed: any newly completed items removed

   Any unchecked item MUST be resolved before the session can close. Return to Phase 5 if items remain open.

2. **Signal readiness to commit.** Do not commit automatically. Present the session summary and await human confirmation.

3. **On human confirmation**, the session is closed. The next scenario requires a fresh `/start-session`.

## Early Exit Conditions

- Any gate in step 1 is not clear → do not signal commit-ready; return to the failing phase.
- Documentation sync gate has unchecked items → do not signal commit-ready; return to Phase 5.
- Reviewer has not yet approved → stop, run `/review` first.

