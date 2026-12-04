---
kind: readme
system: package
prefix: PKG
---

# Package

## Is

The filesystem folder that export writes and import reads, and the boundary that reads and writes
it. The package is the source of truth for every migration: source and target meet only here.

## Does

- Gives runtime code one way to read and write the package: `IPackageAccess`.
- Routes every request to its fixed place in the package layout; callers name only the module and a
  relative path.
- Holds all resume state: cursors, the phase record, continuation tokens and the identity map.
- Keeps a run audit folder per run, with copies of the plan and config and two append-only logs.
- Streams listings in ordinal order and binaries without loading them into memory.

## Owns seams

- S-PKG-001: Package access
- S-PKG-002: Package layout

## Consumes

- Nothing from other systems. The host composition root picks the store.

## Read next

- `rules.md` for the package rules.
- `contracts.md` for the full seam entries.
- `behaviour.md` for proven package behaviour.
- ADR-0002, ADR-0003, ADR-0016, ADR-0022, ADR-0025.
