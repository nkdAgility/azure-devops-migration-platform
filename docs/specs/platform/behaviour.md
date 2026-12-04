---
kind: behaviour
system: platform
prefix: PLT
---

# Platform behaviour

### B-PLT-001: Activity sources are well-known constants

Every activity source name is a constant in `WellKnownActivitySourceNames`, and activities carry job ID and module tags.

- **Proven by:** `test:ActivitySourceRegistrationTests.AllWellKnownSources_AreDeclaredAsConstants`, `test:ActivitySourceRegistrationTests.ActivityTags_CanCarryJobIdAndModule`

### B-PLT-002: Token references resolve from the environment

A token written as `$ENV:NAME` resolves from that environment variable and fails when it is unset or empty; any other value is used as given.

- **Proven by:** `test:TokenResolverTests.Resolve_EnvVarPrefix_ReturnsEnvVarValue`, `test:TokenResolverTests.Resolve_EnvVarPrefix_UnsetVariable_Throws`, `test:TokenResolverTests.Resolve_LiteralToken_ReturnsSameValue`

### B-PLT-003: System tests take live settings from the environment

System tests read the organisation and token from the environment, fail with a clear message when either is missing, and never echo the token.

- **Proven by:** `test:SystemTestLocalExecutionTests.ValidEnvConfiguration_ConnectivitySucceeds`, `test:SystemTestLocalExecutionTests.MissingEnvVars_FailIfNotConfigured_ThrowsWithClearMessage`, `test:SystemTestCiExecutionTests.CiExecution_LiveExecution_PatNotInConnectivityOutput`
- **Rules:** R-PLT-016, R-PLT-020

### B-PLT-004: System tests clean up

System tests leave no artefacts after disposal, also when execution throws after setup.

- **Proven by:** `test:SystemTestLocalExecutionTests.ArtifactCleanup_NoArtifactsPersistAfterDisposal`, `test:SystemTestContextTests.CleanupIsAttempted_WhenExecutionThrowsAfterSetup`

### B-PLT-005: Endpoint options deserialise by registered type

Endpoint options deserialise to the connector type registered for their `type`, matched case-insensitively; an unknown type fails naming the value, and registering one key for two types fails.

- **Proven by:** `test:PolymorphicEndpointOptionsConverterTests.Deserialize_AzureDevOpsServices_ReturnsAzureDevOpsEndpointOptions`, `test:PolymorphicEndpointOptionsConverterTests.Deserialize_UnknownType_ExceptionMessageContainsDiscriminatorValue`, `test:EndpointOptionsTypeRegistryTests.Register_DuplicateKeyWithDifferentType_ThrowsInvalidOperationException`, `test:EndpointOptionsTypeRegistryTests.TryGetType_IsCaseInsensitive`

### B-PLT-006: Config schema errors carry their JSON path

`JsonSchemaConfigValidator` reports unknown and missing required keys with their JSON path, and a valid config returns no errors.

- **Proven by:** `test:SchemaValidationObservabilityTests.Validate_WithUnknownKey_LogsErrorWithJsonPathAndConstraint`, `test:SchemaValidationObservabilityTests.Validate_WithMissingRequired_LogsErrorWithJsonPath`, `test:SchemaValidationObservabilityTests.Validate_WithValidConfig_ReturnsEmptyList`
- **Rules:** R-CLI-007

### B-PLT-007: An absent schema skips validation

When the schema file is absent, validation returns no errors.

- **Proven by:** `test:SchemaValidationObservabilityTests.Validate_WithAbsentSchema_ReturnsEmptyList`

### B-PLT-008: Duplicate config section paths fail schema generation

`SchemaGeneratorHost` exits with a non-zero code and logs an error for each section path that two options classes claim, so the build fails.

- **Proven by:** `test:SchemaGeneratorHostTests.RunAsync_DuplicateSectionPath_LogsErrorNotInformation`
