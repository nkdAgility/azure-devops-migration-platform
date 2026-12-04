---
kind: rules
system: connectors
prefix: CNX
---

# Configuration rules

Configuration code lives in `src/DevOpsMigrationPlatform.Abstractions/Options/` (options types) and
`src/DevOpsMigrationPlatform.Infrastructure/Config/` (loading and validation); connector-specific
endpoint options live in their connector project.

### R-CNX-022: Connector code reads options only through IOptions

Connector code binds configuration through `IOptions<T>` and the job's endpoint options.

- **Why:** typed options are validated once at startup.
- **Applies to:** system:connectors
- **Checked by:** review
- **Source:** ADR-0028
- **Forbidden:** `IConfiguration.GetValue` or indexer reads in connector code.

### R-CNX-023: The schema is generated from the options types

`migration.schema.json` is generated from the registered options sections by `DevOpsMigrationPlatform.SchemaGenerator`.

- **Why:** a hand-kept schema drifts from the code.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions/Options/**`, `src/DevOpsMigrationPlatform.SchemaGenerator/**`
- **Checked by:** `build:DevOpsMigrationPlatform.SchemaGenerator`
- **Source:** ADR-0028

### R-CNX-024: Connector behaviour never branches on the host environment name

Connector code takes every behaviour difference from configuration, never from the host environment name.

- **Why:** the same build must behave the same in every environment.
- **Applies to:** system:connectors
- **Checked by:** review
- **Source:** review

### R-CNX-025: Source and target types name a registered connector

`Source.Type` and `Target.Type` deserialise to the endpoint options registered for that type in `EndpointOptionsTypeRegistry`; an unknown type fails at load, naming the value.

- **Why:** an unknown type would otherwise fail late, after work has started.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure/Serialization/**`
- **Checked by:** `test:PolymorphicEndpointOptionsConverterTests.Deserialize_UnknownType_ExceptionMessageContainsDiscriminatorValue`
- **Source:** ADR-0013

### R-CNX-026: Authentication types

`Authentication.Type` is AccessToken or Windows, or None when the block is omitted; Windows is used only with TeamFoundationServer, which also accepts AccessToken.

- **Why:** each connector supports a known set of credential types.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions/Options/**`
- **Checked by:** review
- **Source:** ADR-0018

### R-CNX-027: Secrets are referenced by environment variable

Credential and URL options accept `$ENV:VARNAME`, resolved where the value is used, so the configuration and the package hold the variable name, not the secret.

- **Why:** secrets stay out of configuration files, the control plane and the package.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions/Options/**`
- **Checked by:** review
- **Source:** ADR-0008

### R-CNX-028: Only ConfigVersion 2.0 loads

A configuration whose `ConfigVersion` is not "2.0", or that has `Scope` or `Extensions` under a module, is rejected at load and at startup validation with a rewrite message naming the keys.

- **Why:** a silent default would run a migration nobody configured.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure/Config/**`
- **Checked by:** `test:ConfigVersionGateTests.Load_V1Config_FailsWithUpgradeInstructions`, `test:ConfigVersionGateTests.Load_V2ConfigWithStrayLegacyKeys_NamesTheKeys`
- **Source:** ADR-0028
- **Forbidden:** a legacy shim or dual-read path.

### R-CNX-029: Invalid options fail at startup

Missing or invalid required options fail validation at startup with a message naming the option.

- **Why:** failing late wastes a run and can leave partial output.
- **Applies to:** `src/DevOpsMigrationPlatform.Infrastructure/Config/**`
- **Checked by:** `test:ConfigVersionGateTests.Validate_ConfigVersion1_FailsWithUpgradeInstructions`
- **Source:** ADR-0028

### R-CNX-030: Breaking configuration changes bump ConfigVersion

Renaming or removing an option bumps `ConfigVersion`, and the old version is rejected with an actionable rewrite message.

- **Why:** operators must know their file no longer means what it did.
- **Applies to:** `src/DevOpsMigrationPlatform.Abstractions/Options/**`
- **Checked by:** review
- **Source:** ADR-0028
