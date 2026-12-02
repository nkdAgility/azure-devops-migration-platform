// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities.LiveRun;

/// <summary>
/// Unit tests for the pure parts of the live run harness (#142): run ids, the prefix and
/// organisation guards, the per-run scenario rewrite and the assert verdict.
/// </summary>
[TestClass]
[TestCategory("CodeTest")]
[TestCategory("UnitTests")]
public class LiveRunTests
{
    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void ManualRunId_HasIssueUserAndMinute()
    {
        var id = LiveRunId.Manual("142", "mh", new DateTimeOffset(2026, 11, 18, 12, 5, 0, TimeSpan.Zero));

        Assert.AreEqual("142-m-mh-202611181205", id);
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void ProjectNames_UseAdpe2ePrefixAndRunId()
    {
        var names = new LiveRunProjects("142-m-mh-202611181205");

        Assert.AreEqual("adpe2e-142-m-mh-202611181205-src", names.Source);
        Assert.AreEqual("adpe2e-142-m-mh-202611181205-tgt", names.Target);
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Guard_AllowsOnlyThisRunsProjects()
    {
        var guard = new LiveRunGuard("142-1");

        guard.RequireOwnedProject("adpe2e-142-1-src");
        Assert.ThrowsExactly<InvalidOperationException>(() => guard.RequireOwnedProject("amte2e-142-1-src"));
        Assert.ThrowsExactly<InvalidOperationException>(() => guard.RequireOwnedProject("adpe2e-142-2-src"));
        Assert.ThrowsExactly<InvalidOperationException>(() => guard.RequireOwnedProject("SomeFixedProject"));
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Guard_AllowsOnlyTheLiveTestOrganisations()
    {
        var guard = new LiveRunGuard("142-1");

        guard.RequireAllowedOrganisation("https://dev.azure.com/nkdagility-adomt-source");
        guard.RequireAllowedOrganisation("https://dev.azure.com/nkdagility-adomt-target/");
        Assert.ThrowsExactly<InvalidOperationException>(() => guard.RequireAllowedOrganisation("https://dev.azure.com/someone-else"));
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Rewrite_PointsEveryEndpointAtThisRun()
    {
        const string scenario = """
        { "MigrationPlatform": {
            "Source": { "Type": "TeamFoundationServer", "Url": "$ENV:AZDEVOPS_SYSTEM_TEST_ORG", "Project": "fixed",
                        "Authentication": { "Type": "AccessToken", "AccessToken": "$ENV:AZDEVOPS_SYSTEM_TEST_PAT" } },
            "Target": { "Type": "AzureDevOpsServices", "Url": "$ENV:TARGET_ORG_URL", "Project": "$ENV:TARGET_PROJECT",
                        "Authentication": { "Type": "AccessToken", "AccessToken": "$ENV:TARGET_PAT" } } } }
        """;
        var run = LiveRunEnvironment.Default("142-1");

        var rewritten = LiveRunScenario.Rewrite(scenario, run);

        var root = JsonNode.Parse(rewritten)!["MigrationPlatform"]!;
        Assert.AreEqual("https://dev.azure.com/nkdagility-adomt-source", (string?)root["Source"]!["Url"]);
        Assert.AreEqual("adpe2e-142-1-src", (string?)root["Source"]!["Project"]);
        Assert.AreEqual("$ENV:LIVE_RUN_TOKEN", (string?)root["Source"]!["Authentication"]!["AccessToken"]);
        Assert.AreEqual("https://dev.azure.com/nkdagility-adomt-target", (string?)root["Target"]!["Url"]);
        Assert.AreEqual("adpe2e-142-1-tgt", (string?)root["Target"]!["Project"]);
        Assert.AreEqual("$ENV:LIVE_RUN_TOKEN", (string?)root["Target"]!["Authentication"]!["AccessToken"]);
        Assert.AreEqual("TeamFoundationServer", (string?)root["Source"]!["Type"], "connector types are kept");
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Rewrite_ReplacesTheSourceProjectNameInsidePathsAndQueries()
    {
        const string scenario = """
        { "MigrationPlatform": {
            "Source": { "Url": "x", "Project": "SourceProject" },
            "Modules": { "Nodes": { "Filters": [ "SourceProject\\Team A" ] } } } }
        """;

        var rewritten = LiveRunScenario.Rewrite(scenario, LiveRunEnvironment.Default("142-1"));

        StringAssert.Contains(rewritten, "adpe2e-142-1-src\\\\Team A");
        Assert.IsFalse(rewritten.Contains("SourceProject", StringComparison.Ordinal));
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Rewrite_ReplacesPlaceholderProjectNamesWhenProjectsComeFromEnvironment()
    {
        const string scenario = """
        { "MigrationPlatform": {
            "Source": { "Url": "$ENV:SOURCE_ORG_URL", "Project": "$ENV:SOURCE_PROJECT" },
            "Target": { "Url": "$ENV:TARGET_ORG_URL", "Project": "$ENV:TARGET_PROJECT" },
            "Tools": { "Map": [ { "Match": "^SourceProject\\\\Team A", "Replacement": "TargetProject\\Team Alpha" } ] } } }
        """;

        var rewritten = LiveRunScenario.Rewrite(scenario, LiveRunEnvironment.Default("142-1"));

        StringAssert.Contains(rewritten, "^adpe2e-142-1-src");
        StringAssert.Contains(rewritten, "adpe2e-142-1-tgt\\\\Team Alpha");
        Assert.IsFalse(rewritten.Contains("$ENV:SOURCE_", StringComparison.Ordinal));
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Rewrite_PointsOrganisationListsAtTheSourceProject()
    {
        const string scenario = """
        { "MigrationPlatform": { "Mode": "Inventory",
            "Organisations": [ { "Type": "AzureDevOpsServices", "Url": "$ENV:AZDEVOPS_SYSTEM_TEST_ORG",
                                 "Projects": [ "SomeFixedProject" ],
                                 "Authentication": { "Type": "AccessToken", "AccessToken": "$ENV:AZDEVOPS_SYSTEM_TEST_PAT" } } ] } }
        """;
        var run = LiveRunEnvironment.Default("142-1");

        var rewritten = LiveRunScenario.Rewrite(scenario, run);

        LiveRunScenario.VerifyResolved(rewritten, run);
        var org = JsonNode.Parse(rewritten)!["MigrationPlatform"]!["Organisations"]![0]!;
        Assert.AreEqual(run.SourceOrganisation, (string?)org["Url"]);
        Assert.AreEqual("adpe2e-142-1-src", (string?)org["Projects"]![0]);
        Assert.AreEqual("$ENV:LIVE_RUN_TOKEN", (string?)org["Authentication"]!["AccessToken"]);
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Verify_RefusesConfigThatStillNamesSharedEnvironment()
    {
        var run = LiveRunEnvironment.Default("142-1");

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            LiveRunScenario.VerifyResolved("""{ "Url": "$ENV:AZDEVOPS_SYSTEM_TEST_ORG" }""", run));
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            LiveRunScenario.VerifyResolved("""{ "Project": "adpe2e-999-1-src" }""", run));
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            LiveRunScenario.VerifyResolved("""{ "Url": "https://dev.azure.com/some-other-org/" }""", run));
        LiveRunScenario.VerifyResolved("""{ "Project": "adpe2e-142-1-tgt", "Url": "https://dev.azure.com/nkdagility-adomt-target" }""", run);
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Verdict_PassesWhenCountsAndSampledFieldsMatch()
    {
        var source = Items(("E2E 1", "a"), ("E2E 2", "b"), ("E2E 3", "c"));
        var target = Items(("E2E 1", "a"), ("E2E 2", "b"), ("E2E 3", "c"));

        var verdict = LiveRunAssert.Compare(source, target, sampleSize: 3);

        Assert.IsTrue(verdict.Passed, string.Join("; ", verdict.Failures));
        Assert.AreEqual(3, verdict.SourceCount);
        Assert.AreEqual(3, verdict.ItemsCheckedFieldByField);
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Verdict_FailsOnCountMismatchAndFieldDifference()
    {
        var source = Items(("E2E 1", "a"), ("E2E 2", "b"), ("E2E 3", "c"));
        var target = Items(("E2E 1", "a"), ("E2E 2", "changed"));

        var verdict = LiveRunAssert.Compare(source, target, sampleSize: 3);

        Assert.IsFalse(verdict.Passed);
        Assert.HasCount(3, verdict.Failures, string.Join("; ", verdict.Failures));
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Verdict_FailsWhenFewerThanThreeItemsCanBeChecked()
    {
        var items = Items(("E2E 1", "a"), ("E2E 2", "b"));

        var verdict = LiveRunAssert.Compare(items, items, sampleSize: 3);

        Assert.IsFalse(verdict.Passed);
    }

    private static List<LiveRunItem> Items(params (string Title, string Description)[] items)
    {
        var list = new List<LiveRunItem>();
        foreach (var (title, description) in items)
        {
            list.Add(new LiveRunItem(title, new Dictionary<string, string?>
            {
                ["System.Title"] = title,
                ["System.Description"] = description,
            }));
        }

        return list;
    }
}
