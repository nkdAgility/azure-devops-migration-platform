---
kind: readme
system: cli
prefix: CLI
---

# CLI

## Is

The `devopsmigration` command line and its terminal UI: the operator's way to submit migration jobs
to the control plane and watch them run. It submits and observes; agents do the migrating.

## Does

- `queue` submits a job whose kind (Inventory, Dependencies, Export, Prepare, Import or Migrate)
  comes from the config, after validating the config against the generated schema.
- `prepare` submits a Prepare job and follows it.
- Follows a job live with `--follow`: progress, diagnostics and counters, chosen by job kind.
- Without `--url`, starts a local control plane and agent (standalone mode); with `--url`, talks to
  that control plane.
- `manage` lists, inspects, pauses, resumes and cancels jobs, and logs in and out of a control plane.
- `tui` opens a terminal UI over every visible job.
- `discovery inventory` and `discovery dependencies` write CSV reports.
- `config` creates migration configs and stores user preferences; `controlplane start` and
  `agent start` run the bundled hosts.
- Points the operator at `.migration/errors.json` in the package when a job fails.

## Owns seams

- None.

## Consumes

- S-CP-002: Job read stream
- S-CP-004: Job submission
- S-PKG-002 (read-only: the location of `.migration/errors.json`)

## Read next

- `rules.md` for the CLI rules.
- `behaviour.md` for proven CLI behaviour.
- `docs/cli-guide.md`, `docs/tui-guide.md` and `docs/ui-mode-contract.md` for operators.
- ADR-0004, ADR-0005, ADR-0007, ADR-0015, ADR-0020.
