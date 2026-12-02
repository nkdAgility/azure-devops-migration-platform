// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities;
using DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities.LiveRun;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.Commands;

[TestClass]
[DoNotParallelize]
public class MigrationExportCommandTests
{
    // ── Unit tests ─────────────────────────────────────────────────────────

    // ── System tests ───────────────────────────────────────────────────────

    /// <summary>
    /// Runs <c>devopsmigration export --config scenarios/SystemTest-Live-Export-AzureDevOps-WorkItems-SingleProject.json --force-fresh</c>
    /// as a subprocess — the exact same invocation as the VS Code launch profile — then
    /// asserts the exit code, the success message, and the output folder contents.
    /// </summary>
    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Live")]
    [TestMethod]
    public async Task Export_ADO_WritesRevisions()
    {
        // ── Arrange: this run's own seeded source project ──────────────────
        await using var run = await LiveRun.StartAsync(nameof(Export_ADO_WritesRevisions), sides: LiveRunSides.Source);
        await run.SeedWorkItemsAsync(count: 3);

        // ── Act ───────────────────────────────────────────────────────────
        var result = await run.RunScenarioAsync(nameof(Export_ADO_WritesRevisions), "scenarios/SystemTest-Live-Export-AzureDevOps-WorkItems-SingleProject.json", TimeSpan.FromMinutes(8));
        var outputDir = result.OutputDirectory;

        // ── Assert: process outcome ───────────────────────────────────────
        Assert.IsFalse(result.TimedOut,
            "CLI timed out after 10 minutes. The export is either hung or the project is very large.");

        Assert.AreEqual(0, result.ExitCode,
            $"CLI exited with code {result.ExitCode}. Check STDOUT/STDERR above.");

        // ── Assert: success message printed by the CLI ────────────────────
        // MigrationExportCommand prints on success (after Spectre ANSI stripping):
        //   "Export complete — <N> work items / <M> revisions written to package."
        var combinedOutput = result.StandardOutput + result.StandardError;
        Assert.IsTrue(
            combinedOutput.Contains("export complete", StringComparison.OrdinalIgnoreCase) ||
            combinedOutput.Contains("work items", StringComparison.OrdinalIgnoreCase),
            "Expected CLI success message ('export complete' or 'work items') not found in output.");

        // Parse work item and revision counts from the success line if present.
        // Pattern: "N work items / M revisions written"
        var countMatch = Regex.Match(combinedOutput,
            @"(\d[\d,]*)\s+work items\s*/\s*(\d[\d,]*)\s+revisions",
            RegexOptions.IgnoreCase);
        if (countMatch.Success)
        {
            var workItems = int.Parse(countMatch.Groups[1].Value.Replace(",", ""));
            var revisions = int.Parse(countMatch.Groups[2].Value.Replace(",", ""));
            Console.WriteLine($"Parsed from CLI output: {workItems} work items, {revisions} revisions");
            Assert.IsTrue(workItems > 0, "CLI reported 0 work items exported.");
            Assert.IsTrue(revisions >= workItems, "Revisions should be >= work items.");
        }

        // ── Assert: output folder contains revision.json files ────────────
        // Org/project nesting places WorkItems under <outputDir>/<org>/<project>/WorkItems/
        var workItemsDirs = Directory.GetDirectories(outputDir, "workitems", SearchOption.AllDirectories);
        Assert.IsTrue(workItemsDirs.Length > 0,
            $"WorkItems directory was not created anywhere under {outputDir}");
        var workItemsDir = workItemsDirs[0];

        var revisionFiles = Directory.GetFiles(workItemsDir, "revision.json", SearchOption.AllDirectories);
        Assert.IsTrue(revisionFiles.Length > 0,
            $"No revision.json files found under {workItemsDir}");

        // Count unique work items (each work item folder contains 1..N revision.json files).
        var workItemDirs = Directory.GetDirectories(workItemsDir, "*", SearchOption.TopDirectoryOnly);
        Console.WriteLine($"Unique work item folders : {workItemDirs.Length}");
        Console.WriteLine($"Total revision.json files: {revisionFiles.Length}");
        Console.WriteLine($"Output directory         : {outputDir}");

        Assert.IsTrue(workItemDirs.Length > 0,
            "Expected at least one work item sub-directory under WorkItems/");
    }

    /// <summary>
    /// Runs <c>devopsmigration export --config scenarios/SystemTest-Live-Export-AzureDevOps-WorkItems-SingleProject.json --force-fresh</c>
    /// as a subprocess and validates that the seeded comments are exported.
    /// 
    /// Every seeded work item has one new comment, which must be exported in its revision's
    /// System.History (comment folders are written only for edited or deleted comments).
    /// </summary>
    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Live")]
    [TestMethod]
    public async Task Export_ADO_WritesComments()
    {
        // ── Arrange: this run's own seeded source project ──────────────────
        await using var run = await LiveRun.StartAsync(nameof(Export_ADO_WritesComments), sides: LiveRunSides.Source);
        await run.SeedWorkItemsAsync(count: 3);

        // ── Act ───────────────────────────────────────────────────────────
        var result = await run.RunScenarioAsync(nameof(Export_ADO_WritesComments), "scenarios/SystemTest-Live-Export-AzureDevOps-WorkItems-SingleProject.json", TimeSpan.FromMinutes(8));
        var outputDir = result.OutputDirectory;

        // ── Assert: process outcome ───────────────────────────────────────
        Assert.IsFalse(result.TimedOut,
            "CLI timed out. The export may be hung or the project is very large.");

        Assert.AreEqual(0, result.ExitCode,
            $"CLI exited with code {result.ExitCode}. Check STDOUT/STDERR above.");

        // ── Assert: success message ───────────────────────────────────────
        var combinedOutput = result.StandardOutput + result.StandardError;
        Assert.IsTrue(
            combinedOutput.Contains("export complete", StringComparison.OrdinalIgnoreCase) ||
            combinedOutput.Contains("work items", StringComparison.OrdinalIgnoreCase),
            "Expected CLI success message not found in output.");

        // ── Assert: comment folders exist ───────────────────────────────────
        // Org/project nesting places WorkItems under <outputDir>/<org>/<project>/WorkItems/
        var workItemsDirs = Directory.GetDirectories(outputDir, "workitems", SearchOption.AllDirectories);
        Assert.IsTrue(workItemsDirs.Length > 0,
            $"WorkItems directory was not created anywhere under {outputDir}");
        var workItemsDir = workItemsDirs[0];

        // A new comment travels in its revision's System.History; comment folders (*-<id>-c<commentId>)
        // are written only for edited or deleted comments. Every seeded item has one new comment, so
        // each one's text must be in the exported history.
        var histories = Directory.GetFiles(workItemsDir, "revision.json", SearchOption.AllDirectories)
            .Select(File.ReadAllText)
            .Where(json => json.Contains("System.History", StringComparison.Ordinal))
            .ToList();
        for (var i = 1; i <= run.Seeded.Count; i++)
        {
            var expected = $"Comment on item {i}";
            Assert.IsTrue(histories.Any(h => h.Contains(expected, StringComparison.Ordinal)),
                $"The seeded comment '{expected}' was not exported in any revision's System.History under {workItemsDir}.");
        }
        // ── Assert: at least revisions exist ──────────────────────────────
        var revisionFiles = Directory.GetFiles(workItemsDir, "revision.json", SearchOption.AllDirectories);
        Assert.IsTrue(revisionFiles.Length > 0,
            $"No revision.json files found under {workItemsDir}");

        Console.WriteLine($"Total revision.json files: {revisionFiles.Length}");
        Console.WriteLine($"Output directory: {outputDir}");
    }
}
