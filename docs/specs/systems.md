---
kind: systems
system: all
prefix: ALL
---

# Systems

Each line maps a system to the source paths it owns; its ID prefix is in the front matter of its folder's files. A path belongs to exactly one
system.

- package: src/DevOpsMigrationPlatform.Abstractions.Storage/, src/DevOpsMigrationPlatform.Infrastructure.Storage.FileSystem/, src/DevOpsMigrationPlatform.Infrastructure.Storage.AzureBlob/
- control-plane: src/DevOpsMigrationPlatform.ControlPlane/, src/DevOpsMigrationPlatform.ControlPlaneHost/, src/DevOpsMigrationPlatform.Abstractions.ControlPlane/, src/DevOpsMigrationPlatform.Infrastructure.ControlPlane/, tests/DevOpsMigrationPlatform.ControlPlane.Tests/, tests/DevOpsMigrationPlatform.Infrastructure.ControlPlane.Tests/
- agent: src/DevOpsMigrationPlatform.Abstractions.Agent/, src/DevOpsMigrationPlatform.Infrastructure.Agent/, src/DevOpsMigrationPlatform.MigrationAgent/, src/DevOpsMigrationPlatform.TfsMigrationAgent/, tests/DevOpsMigrationPlatform.Infrastructure.Agent.Tests/, tests/DevOpsMigrationPlatform.MigrationAgent.Tests/, tests/DevOpsMigrationPlatform.TfsMigrationAgent.Tests/
- connectors: src/DevOpsMigrationPlatform.Infrastructure.AzureDevOps/, src/DevOpsMigrationPlatform.Infrastructure.TfsObjectModel/, src/DevOpsMigrationPlatform.Infrastructure.Simulated/, tests/DevOpsMigrationPlatform.Infrastructure.AzureDevOps.Tests/, tests/DevOpsMigrationPlatform.Infrastructure.Simulated.Tests/
- cli: src/DevOpsMigrationPlatform.CLI.Migration/, tests/DevOpsMigrationPlatform.CLI.Migration.Tests/
- platform: src/DevOpsMigrationPlatform.Abstractions/, src/DevOpsMigrationPlatform.Infrastructure/, src/DevOpsMigrationPlatform.ServiceDefaults/, src/DevOpsMigrationPlatform.AppHost/, src/DevOpsMigrationPlatform.SchemaGenerator/, tests/DevOpsMigrationPlatform.Testing.Dsl/, tests/DevOpsMigrationPlatform.Abstractions.Tests/, tests/DevOpsMigrationPlatform.Infrastructure.Tests/, tests/DevOpsMigrationPlatform.SchemaGenerator.Tests/, build.ps1, Directory.Packages.props, default.runsettings, src/Directory.Build.props, tests/Directory.Build.props, tests/test-session.runsettings, .github/workflows/