---
kind: architecture
system: platform
prefix: PLT
---

# Platform architecture

## Parts

| Part | Where | What it does |
| --- | --- | --- |
| Shared abstractions | `src/DevOpsMigrationPlatform.Abstractions/` | Wire types, `MigrationPlatformOptions`, `ConfigTokenResolver` and the well-known metric names |
| Shared infrastructure | `src/DevOpsMigrationPlatform.Infrastructure/` | Serialization, including `PolymorphicEndpointOptionsConverter` for endpoint `type` |
| ServiceDefaults | `src/DevOpsMigrationPlatform.ServiceDefaults/` | Health checks and telemetry wiring for every .NET 10 host |
| AppHost | `src/DevOpsMigrationPlatform.AppHost/` | The Aspire development topology |
| Schema generator | `src/DevOpsMigrationPlatform.SchemaGenerator/` | Generates `migration.schema.json` from the options types at build time |
| Test DSL | `tests/DevOpsMigrationPlatform.Testing.Dsl/` | The internal MSTest DSL that behavioural tests are written on |
| Build | `build.ps1`, `Directory.Packages.props`, `.github/workflows/` | Builds, tests and packages every host; pins dependencies |

## How it flows

```mermaid
flowchart TB
  Abs[Abstractions: wire types, options, metric names] --> CLI[CLI]
  Abs --> CP[Control plane]
  Abs --> AG[Agents net10 + net481]
  Infra[Infrastructure: serialization, config] --> CLI
  Infra --> AG
  SD[ServiceDefaults] --> CP
  SD --> AG
  Gen[SchemaGenerator] --> Schema[migration.schema.json]
  AppHost[AppHost] --> CP
  Build[build.ps1] --> All[Every host and test project]
```

Shared wire types multi-target .NET 10 and .NET Framework 4.8.1, so both agents, the control plane and the CLI exchange the same shapes.
Configs carry `$ENV:NAME` references, and `ConfigTokenResolver` swaps in the values at load time.
Endpoint options deserialise to the connector type registered for their `type` through `PolymorphicEndpointOptionsConverter`.
The schema generator builds `migration.schema.json` from the options types, and the CLI validates configs against it.
Activity sources and metrics share one dotted `platform.*` namespace, named in the well-known metric name classes.
Every .NET 10 host takes health and telemetry from ServiceDefaults, and the AppHost runs the development topology.
`build.ps1` is the entry point for building, testing and packaging, with warnings treated as errors.
Tests run on the internal DSL, tagged by family and category, and climb a ladder from fast in-process tests to live runs.

## Constraints

- R-CON-007: Behaviour changes start from a failing test
- R-CON-008: Every test carries its family and category tags
- R-ALL-006: Metric names follow platform.<domain>.<phase>.<measure>
- R-ALL-009: .NET 10 hosts take health and telemetry from ServiceDefaults
- R-ALL-010: Shared contracts live in the Abstractions projects
- R-ALL-023: Multi-targeted contracts are tested on both frameworks
- R-PLT-001: One AppHost and one ServiceDefaults
- R-PLT-002: build.ps1 is the single build and test entry point
- R-PLT-003: Every host is built and packaged by build.ps1
- R-PLT-004: Warnings are errors
- R-PLT-005: Dependencies are pinned and secrets are scanned
- R-PLT-007: TFS Object Model code stays in net481 projects
- R-PLT-008: Metric names share one dotted namespace
- R-PLT-009: Every test carries a family tag and a category tag
- R-PLT-010: A test's category follows what it needs
- R-PLT-012: Tests are MSTest on the internal DSL
- R-CNX-023: The schema is generated from the options types
- R-CNX-027: Secrets are referenced by environment variable

## Decisions

- ADR-0007: Compiler-Enforced Project Boundary Topology
- ADR-0011: Unified `platform.*` Metric Namespace
- ADR-0013: Simulated Connector as First-Class CI Infrastructure
- ADR-0017: Capability Seam Ethos and TDD Architecture Governance
- ADR-0018: Compatibility-Only Guard Clauses
- ADR-0031: CI-Enforced Governance Gates
