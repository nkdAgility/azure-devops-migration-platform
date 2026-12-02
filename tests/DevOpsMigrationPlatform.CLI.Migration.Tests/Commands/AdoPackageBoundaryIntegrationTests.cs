// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.IO;
using System.Linq;
using DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities;
using DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities.LiveRun;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.Commands;

[TestClass]
[DoNotParallelize]
public class AdoPackageBoundaryIntegrationTests
{
    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Live")]
    [TestMethod]
    public async Task Queue_Export_ADO_WritesAuthoritativeAndProjectScopedPackageState()
    {
        // ── Arrange: this run's own seeded source project ──────────────────
        await using var run = await LiveRun.StartAsync(nameof(Queue_Export_ADO_WritesAuthoritativeAndProjectScopedPackageState), sides: LiveRunSides.Source);
        await run.SeedWorkItemsAsync(count: 3);

        // ── Act ───────────────────────────────────────────────────────────
        var result = await run.RunScenarioAsync(nameof(Queue_Export_ADO_WritesAuthoritativeAndProjectScopedPackageState), "scenarios/SystemTest-Live-Export-AzureDevOps-WorkItems-SingleProject.json", TimeSpan.FromMinutes(8));
        var outputDir = result.OutputDirectory;

        Assert.IsFalse(result.TimedOut, "CLI timed out.");
        Assert.AreEqual(0, result.ExitCode,
            $"CLI exited with code {result.ExitCode}. STDOUT:\n{result.StandardOutput}\nSTDERR:\n{result.StandardError}");

        var rootMigrationConfig = Directory.GetFiles(outputDir, "migration-config.json", SearchOption.AllDirectories)
            .FirstOrDefault(path =>
                path.Contains($"{Path.DirectorySeparatorChar}.migration{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) &&
                !path.Contains($"{Path.DirectorySeparatorChar}runs{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));
        Assert.IsNotNull(rootMigrationConfig, "Expected root authoritative .migration/migration-config.json.");

        var rootPlan = Directory.GetFiles(outputDir, "plan.json", SearchOption.AllDirectories)
            .FirstOrDefault(path =>
                path.Contains($"{Path.DirectorySeparatorChar}.migration{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) &&
                !path.Contains($"{Path.DirectorySeparatorChar}runs{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));
        Assert.IsNotNull(rootPlan, "Expected root authoritative .migration/plan.json.");

        var projectCursorFiles = Directory.GetFiles(outputDir, "export.workitems.cursor.json", SearchOption.AllDirectories);
        Assert.IsTrue(projectCursorFiles.Length > 0,
            $"Expected project-scoped export.workitems.cursor.json under <org>/<project>/.migration somewhere in {outputDir}.");
    }
}
