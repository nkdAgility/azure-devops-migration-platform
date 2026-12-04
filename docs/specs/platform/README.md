---
kind: readme
system: platform
prefix: PLT
---

# Platform

## Is

The shared code every other system builds on, and the build, test and hosting rules for the whole
repository. It holds the shared abstractions and wire types, shared infrastructure (configuration,
serialization, telemetry names), the Aspire AppHost, ServiceDefaults, the schema generator and the
test DSL.

## Does

- Defines the shared wire types the CLI, control plane and agents exchange (`JobMetrics`,
  `MigrationCounters`, `ProgressEvent`), multi-targeted for .NET 10 and .NET Framework 4.8.1.
- Resolves `$ENV:NAME` token references, so configs carry variable names, not secrets.
- Deserialises endpoint options to the connector type registered for their `type`.
- Generates `migration.schema.json` at build time and validates configs against it.
- Names every activity source and metric under one scheme.
- Builds, tests and packages every host through `build.ps1`.
- Sets the test ladder, the tagging, mock and assertion rules, and the live-test environment rules.
- Hosts the development topology in one Aspire AppHost with shared ServiceDefaults.

## Owns seams

- None.

## Consumes

- Nothing from other systems.

## Read next

- `rules.md` for build, hosting and shared-code rules.
- `rules-testing.md` for test and live-environment rules.
- `behaviour.md` for proven platform behaviour.
- `../connectors/rules-configuration.md` for configuration rules (R-CNX-022 to R-CNX-030).
- ADR-0007, ADR-0011, ADR-0013, ADR-0017, ADR-0018, ADR-0031.
