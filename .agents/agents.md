# Azure DevOps Migration Platform

Moves Azure DevOps and TFS data through a versioned package on disk:
**Source → Package → Target**, in the phases Inventory, Dependencies, Export, Prepare and Import.

## The constitution

These ten rules hold for every change. The full text is in `.specify/memory/constitution.md`.

1. R-CON-001: Source and target meet only through the package.
2. R-CON-002: Only migration agents write the package.
3. R-CON-003: The control plane coordinates and never executes.
4. R-CON-004: Unbounded data is streamed.
5. R-CON-005: Every step resumes from package state.
6. R-CON-006: One canonical seam per concern.
7. R-CON-007: Behaviour changes start from a failing test.
8. R-CON-008: Every test carries its family and category tags.
9. R-CON-009: Agent telemetry uses the unified worker-event channel.
10. R-CON-010: Every connector implements every capability.

## Before you change anything

1. Find the system each file belongs to in `docs/specs/systems.md`.
2. Read that system's `docs/specs/<system>/rules.md` and `contracts.md`, and the root
   `docs/specs/rules.md`. Terms are in `docs/specs/lexicon.md`.
3. Keep to every rule and seam guarantee in scope. Where a change needs one to change, stop and ask
   Martin; a seam change also needs an ADR in `docs/adr/`.
4. In your completion report, list the rule and seam IDs in scope and say how each was kept.

## How work runs

- Work follows the Definition of Workflow in `.specify/memory/workflow.json`; the done checks are
  in `.specify/memory/done-checks.json`.
- Never run `git commit` or `git push` unless Martin asks.
- When unsure, stop and ask Martin. Do not improvise.
