---
kind: readme
system: connectors
prefix: CNX
---

# Connectors

## Is

The code that talks to a real or simulated source and target system: Simulated,
AzureDevOpsServices and TeamFoundationServer. A connector reads from a source during export and
writes to a target during import; it never talks to the other side directly.

## Does

- Implements each source and target capability once per connector, behind interfaces declared in
  `DevOpsMigrationPlatform.Abstractions.Agent`.
- Enumerates work items in date windows under the WIQL result limit, page by page, with resumable
  continuation tokens.
- Retries transient Azure DevOps failures through one retry policy.
- Declares which optional capabilities it supports, so extensions skip what a connector lacks.
- Looks up target identities for Prepare.
- Creates and tears down ephemeral test projects on every connector.
- Runs the TeamFoundationServer connector only on .NET Framework 4.8.1 inside the TFS agent.
- Provides the Simulated connector as offline, deterministic CI infrastructure.
- Binds source, target and authentication options from configuration (`rules-configuration.md`).

## Owns seams

- S-CNX-001: Identity adapter
- S-CNX-002: Connector capabilities
- S-CNX-003: Work item fetch

## Consumes

- S-PKG-001: Package access (the TFS agent, through `IPackageAccess`).
- S-AGT-006 (module phase) and S-AGT-013 (identity translation) call these seams.

## Read next

- `rules.md` for the connector rules.
- `rules-configuration.md` for the configuration rules.
- `contracts.md` for the full seam entries.
- `behaviour.md` for proven connector behaviour.
- ADR-0007, ADR-0013, ADR-0017, ADR-0018, ADR-0024, ADR-0028.
