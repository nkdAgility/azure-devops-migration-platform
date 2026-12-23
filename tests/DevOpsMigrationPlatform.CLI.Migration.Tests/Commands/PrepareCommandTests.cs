// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.IO;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.Commands;

/// <summary>
/// Tests for the <c>prepare</c> command.
/// Prepare submits a lightweight probe job through the full pipeline
/// (CLI → Control Plane → Agent → ArtefactStore) to validate end-to-end connectivity.
/// </summary>
[TestClass]
[TestCategory("SystemTest")]
[TestCategory("SystemTest_Simulated")]
[DoNotParallelize]
public class PrepareCommandTests
{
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
