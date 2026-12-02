// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions.Agent.Context;
using DevOpsMigrationPlatform.Abstractions.Organisations;
using DevOpsMigrationPlatform.Infrastructure.AzureDevOps.Identity;
using DevOpsMigrationPlatform.Infrastructure.AzureDevOps.Platform.AzureDevOpsAccess;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.Services.Common;
using Microsoft.VisualStudio.Services.WebApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace DevOpsMigrationPlatform.Infrastructure.Agent.Tests.Identity;

/// <summary>
/// Live integration test for <c>AzureDevOpsIdentityAdapter</c> against the live-test target
/// organisation (operator decision: the ADO adapter's correctness is verified by a live
/// SystemTest, since the ADO SDK identity types are not cleanly unit-mockable).
/// It searches for the identity the run is signed in as, which always exists, so it needs no
/// provisioned test identity. Authenticates with an Entra token (<c>LIVE_RUN_TOKEN</c> in CI,
/// otherwise <c>az login</c>), never a stored PAT. Missing prerequisites fail; they never skip.
/// </summary>
[TestClass]
[TestCategory("SystemTest")]
[TestCategory("SystemTest_Live")]
public sealed class AzureDevOpsIdentityAdapterSystemTests
{
    private const string TargetOrganisation = "https://dev.azure.com/nkdagility-adomt-target";
    private const string AzureDevOpsResource = "499b84ac-1321-427f-aa17-267ca6975798";

    private static async Task<(AzureDevOpsIdentityAdapter Adapter, string Upn, string DisplayName)> CreateAdapterAsync()
    {
        var token = AcquireToken();
        using var connection = new VssConnection(new Uri(TargetOrganisation), new VssBasicCredential(string.Empty, token));
        await connection.ConnectAsync();
        var me = connection.AuthorizedIdentity;
        var upn = me.Properties.TryGetValue("Account", out var account) ? account?.ToString() ?? string.Empty : string.Empty;
        Assert.IsFalse(string.IsNullOrWhiteSpace(upn), "The signed-in identity has no account name to search for.");

        var endpoint = new OrganisationEndpoint
        {
            ResolvedUrl = TargetOrganisation,
            Type = "AzureDevOpsServices",
            Authentication = new OrganisationEndpointAuthentication { ResolvedAccessToken = token },
        };

        var target = new Mock<ITargetEndpointInfo>();
        target.Setup(t => t.ToOrganisationEndpoint()).Returns(endpoint);
        target.SetupGet(t => t.ConnectorType).Returns("AzureDevOpsServices");
        target.SetupGet(t => t.Project).Returns(string.Empty);

        var adapter = new AzureDevOpsIdentityAdapter(
            new AzureDevOpsClientFactory(),
            target.Object,
            NullLogger<AzureDevOpsIdentityAdapter>.Instance);
        return (adapter, upn, me.ProviderDisplayName);
    }

    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Live")]
    [TestMethod]
    public async Task FindByUpnAsync_Live_ReturnsMatchingCandidate()
    {
        var (adapter, upn, _) = await CreateAdapterAsync();

        var candidates = await adapter.FindByUpnAsync(upn, string.Empty, CancellationToken.None);

        Assert.IsTrue(candidates.Count >= 1, $"Expected at least one target candidate for UPN '{upn}'.");
    }

    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Live")]
    [TestMethod]
    public async Task FindByDisplayNameAsync_Live_ReturnsMatchingCandidate()
    {
        var (adapter, upn, _) = await CreateAdapterAsync();
        // The organisation's stored display name can differ from the sign-in's own
        // (e.g. "Name Company.com"), so search for the name the organisation holds.
        var byUpn = await adapter.FindByUpnAsync(upn, string.Empty, CancellationToken.None);
        Assert.IsTrue(byUpn.Count >= 1, $"Expected the signed-in identity '{upn}' in the target organisation.");
        var displayName = byUpn[0].DisplayName;
        Assert.IsFalse(string.IsNullOrWhiteSpace(displayName), $"The identity '{upn}' has no display name in the target organisation.");

        var candidates = await adapter.FindByDisplayNameAsync(displayName, string.Empty, CancellationToken.None);

        Assert.IsTrue(candidates.Count >= 1, $"Expected at least one target candidate for display name '{displayName}'.");
    }

    private static string AcquireToken()
    {
        var fromEnv = Environment.GetEnvironmentVariable("LIVE_RUN_TOKEN");
        if (!string.IsNullOrWhiteSpace(fromEnv))
            return fromEnv.Trim();

        try
        {
            var psi = new ProcessStartInfo(OperatingSystem.IsWindows() ? "cmd.exe" : "az")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            if (OperatingSystem.IsWindows())
            {
                psi.ArgumentList.Add("/c");
                psi.ArgumentList.Add("az");
            }

            foreach (var a in new[] { "account", "get-access-token", "--resource", AzureDevOpsResource, "--query", "accessToken", "-o", "tsv" })
                psi.ArgumentList.Add(a);

            using var p = Process.Start(psi)!;
            // Read both streams concurrently and enforce one deadline: a stalled az must not hang the test.
            var stdout = p.StandardOutput.ReadToEndAsync();
            var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(60_000))
            {
                try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                Assert.Fail("BLOCKED — live environment unavailable: 'az account get-access-token' did not finish within 60 seconds.");
            }

            p.WaitForExit();
            var output = stdout.GetAwaiter().GetResult().Trim();
            _ = stderr.GetAwaiter().GetResult();
            if (p.ExitCode == 0 && output.Length > 0)
                return output;
        }
        catch (Exception ex) when (ex is not AssertFailedException)
        {
            // fall through to BLOCKED; a timeout failure above keeps its own message
        }

        Assert.Fail("BLOCKED — live environment unavailable: no Entra token. Set LIVE_RUN_TOKEN (CI, OIDC) or run 'az login'.");
        return null!;
    }
}
