// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities.LiveRun;

/// <summary>
/// Live proof of the harness (#142): fresh per-run projects in nkdagility-adomt-source and
/// nkdagility-adomt-target, a REST → REST migration, a field-by-field target check, a re-run
/// with no duplicates, and run-scoped cleanup.
/// </summary>
[TestClass]
[TestCategory("SystemTest")]
[TestCategory("SystemTest_Live")]
public class LiveRunHarnessLiveTests
{
    [TestMethod]
    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Live")]
    [Timeout(1_200_000, CooperativeCancellation = true)]
    public async Task LiveRun_MigratesSeededItemsBetweenPerRunProjects_AndCleansUp()
    {
        await using (var run = await LiveRun.StartAsync(nameof(LiveRun_MigratesSeededItemsBetweenPerRunProjects_AndCleansUp)))
        {
            var environment = run.Environment;
            // The scenario migrates only SourceProject\Team A.
            await run.SeedWorkItemsAsync(count: 3, area: "Team A");
            var config = run.PrepareScenario(Path.Combine(CliRunner.FindRepoRoot(), "scenarios", "SystemTest-Live-Migrate-AzureDevOps-Complete.json"));

            var first = await CliRunner.RunTestAsync(nameof(LiveRun_MigratesSeededItemsBetweenPerRunProjects_AndCleansUp),
                ["queue", "--config", config, "--force-fresh"], env: run.CliEnvironment, timeout: TimeSpan.FromMinutes(8), cleanOutputFolder: true);
            Console.WriteLine(first.StandardOutput);
            Console.WriteLine(first.StandardError);
            Assert.AreEqual(0, first.ExitCode, "first migration failed");

            var verdict = await run.AssertTargetAsync();
            Assert.IsTrue(verdict.Passed, verdict.ToString());

            var second = await CliRunner.RunTestAsync(nameof(LiveRun_MigratesSeededItemsBetweenPerRunProjects_AndCleansUp),
                ["queue", "--config", config], env: run.CliEnvironment, timeout: TimeSpan.FromMinutes(8));
            Assert.AreEqual(0, second.ExitCode, "re-run failed");
            var afterRerun = await run.ReadItemsAsync(environment.TargetOrganisation, environment.Projects.Target);
            Assert.AreEqual(run.Seeded.Count, afterRerun.Count, "re-running the migration created duplicates");

            await run.DisposeAsync();
            await run.AssertCleanedUpAsync();
            Console.WriteLine($"Live E2E (REST -> REST): run adpe2e-{run.RunId}, scenarios/SystemTest-Live-Migrate-AzureDevOps-Complete.json, passed; target inspected: {verdict}; re-run {afterRerun.Count} items, no duplicates");
        }
    }

    /// <summary>
    /// Object Model → REST (#220): Inventory and Export through the TeamFoundationServer connector
    /// (net481 TfsMigrationAgent), Prepare, Import and Validate through AzureDevOpsServices, as one
    /// job across both agents (#169), between this run's own projects.
    /// </summary>
    [TestMethod]
    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Live")]
    [Timeout(1_500_000, CooperativeCancellation = true)]
    public async Task LiveRun_MigratesSeededItemsFromObjectModelToRest_AndCleansUp()
    {
        const string scenario = "scenarios/SystemTest-Live-Migrate-TFS-AzureDevOps-Complete.json";
        await using (var run = await LiveRun.StartAsync(nameof(LiveRun_MigratesSeededItemsFromObjectModelToRest_AndCleansUp)))
        {
            var environment = run.Environment;
            await run.SeedWorkItemsAsync(count: 3);

            var first = await run.RunScenarioAsync(nameof(LiveRun_MigratesSeededItemsFromObjectModelToRest_AndCleansUp), scenario, TimeSpan.FromMinutes(10));
            Assert.AreEqual(0, first.ExitCode, "first migration failed");

            var verdict = await run.AssertTargetAsync();
            Assert.IsTrue(verdict.Passed, verdict.ToString());

            var second = await run.RunScenarioAsync(nameof(LiveRun_MigratesSeededItemsFromObjectModelToRest_AndCleansUp), scenario, TimeSpan.FromMinutes(10), forceFresh: false);
            Assert.AreEqual(0, second.ExitCode, "re-run failed");
            var afterRerun = await run.ReadItemsAsync(environment.TargetOrganisation, environment.Projects.Target);
            Assert.AreEqual(run.Seeded.Count, afterRerun.Count, "re-running the migration created duplicates");

            await run.DisposeAsync();
            await run.AssertCleanedUpAsync();
            Console.WriteLine($"Live E2E (Object Model -> REST): run adpe2e-{run.RunId}, {scenario}, passed; target inspected: {verdict}; re-run {afterRerun.Count} items, no duplicates");
        }
    }
}
