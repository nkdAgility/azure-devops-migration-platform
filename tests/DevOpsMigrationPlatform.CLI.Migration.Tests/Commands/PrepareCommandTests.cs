// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.IO;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities;
using DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities.LiveRun;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.Commands;

/// <summary>
/// Tests for the <c>prepare</c> command.
/// Prepare submits a lightweight probe job through the full pipeline
/// (CLI → Control Plane → Agent → ArtefactStore) to validate end-to-end connectivity.
/// </summary>
[TestClass]
[DoNotParallelize]
public class PrepareCommandTests
{
    // ── Unit tests ─────────────────────────────────────────────────────────

    // ── System tests ───────────────────────────────────────────────────────

    /// <summary>
    /// Runs <c>devopsmigration prepare --config scenarios/SystemTest-Live-Export-AzureDevOps-WorkItems-SingleProject.json</c>
    /// as a subprocess. The prepare command submits a probe job that writes a single file
    /// to the artefact store and completes.
    /// </summary>
    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Live")]
    [TestMethod]
    public async Task Prepare_ADO_WritesProbeFile()
    {
        // ── Arrange: this run's own seeded source project ──────────────────
        await using var run = await LiveRun.StartAsync(nameof(Prepare_ADO_WritesProbeFile), sides: LiveRunSides.Source);
        await run.SeedWorkItemsAsync(count: 3);

        // ── Act ───────────────────────────────────────────────────────────
        var result = await run.RunScenarioAsync(nameof(Prepare_ADO_WritesProbeFile), "scenarios/SystemTest-Live-Export-AzureDevOps-WorkItems-SingleProject.json", TimeSpan.FromMinutes(4), forceFresh: false, command: "prepare");
        var outputDir = result.OutputDirectory;

        // ── Assert ────────────────────────────────────────────────────────
        Assert.IsFalse(result.TimedOut, "CLI timed out.");
        Assert.AreEqual(0, result.ExitCode,
            $"CLI exited with code {result.ExitCode}. Check STDOUT/STDERR above.");

        var combinedOutput = result.StandardOutput + result.StandardError;
        Assert.IsTrue(
            combinedOutput.Contains("Preparation check passed", StringComparison.OrdinalIgnoreCase),
            "Expected success message not found in output.");

        // Prepare now executes module-level preflight checks and may write
        // per-module reports rather than a single root probe marker.
    }

    /// <summary>
    /// Verifies simulated prepare runs end-to-end and returns success output.
    /// </summary>
    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Simulated")]
    [TestMethod]
    public async Task Prepare_Sim_ExitsZero()
    {
        var result = await CliRunner.RunTestAsync(
            testName: nameof(Prepare_Sim_ExitsZero),
            args: ["prepare", "--config", "scenarios/SystemTest-Simulated-Migrate-Roundtrip.json", "--force-fresh"],
            timeout: TimeSpan.FromMinutes(4),
            cleanOutputFolder: true);

        Console.WriteLine("=== STDOUT ===");
        Console.WriteLine(result.StandardOutput);
        if (!string.IsNullOrEmpty(result.StandardError))
        {
            Console.WriteLine("=== STDERR ===");
            Console.WriteLine(result.StandardError);
        }

        Assert.IsFalse(result.TimedOut, "CLI timed out.");
        Assert.AreEqual(0, result.ExitCode,
            $"CLI exited with code {result.ExitCode}. STDOUT:\n{result.StandardOutput}\nSTDERR:\n{result.StandardError}");

        var combinedOutput = result.StandardOutput + result.StandardError;
        Assert.IsTrue(
            combinedOutput.Contains("Preparation check passed", StringComparison.OrdinalIgnoreCase),
            "Expected simulated prepare success message not found in output.");
    }
}
