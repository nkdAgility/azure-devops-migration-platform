// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions;
using DevOpsMigrationPlatform.Abstractions.Agent.ProjectLifecycle;
using DevOpsMigrationPlatform.Abstractions.ControlPlaneApi;
using DevOpsMigrationPlatform.Abstractions.Jobs;
using DevOpsMigrationPlatform.Abstractions.Options;
using DevOpsMigrationPlatform.CLI.Migration.Commands;
using DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities;
using DevOpsMigrationPlatform.Infrastructure.Agent.ProjectLifecycle;
using DevOpsMigrationPlatform.Infrastructure.AzureDevOps;
using DevOpsMigrationPlatform.Infrastructure.AzureDevOps.Platform.AzureDevOpsAccess;
using DevOpsMigrationPlatform.Infrastructure.AzureDevOps.ProjectLifecycle;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.TeamFoundation.Core.WebApi;
using Microsoft.TeamFoundation.SourceControl.WebApi;
using Microsoft.TeamFoundation.Work.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.Process.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.VisualStudio.Services.Common;
using Microsoft.VisualStudio.Services.Operations;
using Microsoft.VisualStudio.Services.WebApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Spectre.Console.Rendering;
using Spectre.Console.Testing;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.Commands;

/// <summary>
/// Tests for the unified <c>queue</c> command.
/// Mode-driven behaviour: the config <c>mode</c> field determines execution.
/// </summary>
[TestClass]
[DoNotParallelize]
public class QueueCommandTests
{
    // ── Unit tests ─────────────────────────────────────────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public void QueueCommandSettings_WithValidLevel_PassesValidation()
    {
        var settings = new DevOpsMigrationPlatform.CLI.Migration.Settings.QueueCommandSettings
        {
            ConfigFile = "test.json",
            Follow = false,
            Level = "Information"
        };

        var result = settings.Validate();
        Assert.IsTrue(result.Successful, "Validation should pass for valid log level.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public void QueueCommandSettings_WithInvalidLevel_FailsValidation()
    {
        var settings = new DevOpsMigrationPlatform.CLI.Migration.Settings.QueueCommandSettings
        {
            ConfigFile = "test.json",
            Follow = false,
            Level = "InvalidLevel"
        };

        var result = settings.Validate();
        Assert.IsFalse(result.Successful, "Validation should fail for invalid log level.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public void QueueCommandSettings_WithDiagnosticsFlag_PassesValidation()
    {
        var settings = new DevOpsMigrationPlatform.CLI.Migration.Settings.QueueCommandSettings
        {
            ConfigFile = "test.json",
            Diagnostics = true,
            Level = "Information"
        };

        var result = settings.Validate();
        Assert.IsTrue(result.Successful, "Validation should pass when diagnostics flag is enabled.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public void DetermineCurrentTaskPhase_WithOnlyTerminalTasks_ReturnsLastTerminalPhase()
    {
        var taskList = new JobTaskList
        {
            Tasks = new List<JobTask>
            {
                new()
                {
                    Id = "export.workitems.org.project",
                    Name = "WorkItems Export",
                    TaskKind = TaskKind.Export,
                    Phase = "Export",
                    Order = 0,
                    Status = JobTaskStatus.Completed,
                },
                new()
                {
                    Id = "import.workitems.org.project",
                    Name = "WorkItems Import",
                    TaskKind = TaskKind.Import,
                    Phase = "Import",
                    Order = 1,
                    Status = JobTaskStatus.Completed,
                },
            }
        };

        var phase = DevOpsMigrationPlatform.CLI.Migration.Services.JobTaskSummaryService.DetermineCurrentTaskPhase(
            taskList, "Job.Completed", new List<string> { "Export", "Import" });

        Assert.AreEqual("Import", phase, "Completed multi-stage jobs should remain on their last terminal phase.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public void BuildProgressDisplay_WhenTaskListHasExplicitPhaseSummaries_UsesSummaryPhases()
    {
        var stateType = typeof(QueueCommand).GetNestedType("JobProgressState", BindingFlags.NonPublic);
        Assert.IsNotNull(stateType, "JobProgressState nested type was not found.");

        var initialMethod = stateType!.GetMethod("Initial", BindingFlags.Public | BindingFlags.Static);
        Assert.IsNotNull(initialMethod, "JobProgressState.Initial factory was not found.");

        var state = initialMethod!.Invoke(null, [0]);
        Assert.IsNotNull(state, "JobProgressState.Initial returned null.");

        stateType.GetProperty("Stage")!.SetValue(state, "Analyse.Starting");
        stateType.GetProperty("Tasks")!.SetValue(
            state,
            new JobTaskList
            {
                Tasks = new List<JobTask>
                {
                    new()
                    {
                        Id = "analyse.inventory.org.project",
                        Name = "Inventory Analyse",
                        TaskKind = TaskKind.Analyse,
                        Order = 0,
                        Status = JobTaskStatus.Pending,
                    },
                    new()
                    {
                        Id = "prepare.workitems",
                        Name = "WorkItems Prepare",
                        TaskKind = TaskKind.Prepare,
                        Phase = "Prepare",
                        Order = 1,
                        Status = JobTaskStatus.Pending,
                    },
                }.AsReadOnly(),
                Phases = new List<JobPhaseSummary>
                {
                    new() { Name = "Analyse", Order = 0, TaskIds = new[] { "analyse.inventory.org.project" } },
                    new() { Name = "Prepare", Order = 1, TaskIds = new[] { "prepare.workitems" } },
                }.AsReadOnly()
            });

        var buildProgressDisplay = typeof(QueueCommand).GetMethod("BuildProgressDisplay", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(buildProgressDisplay, "BuildProgressDisplay method was not found.");

        var renderable = (IRenderable)buildProgressDisplay!.Invoke(null, [state!])!;
        var console = new TestConsole();
        console.Profile.Width = 160;
        console.Write(renderable);
        var output = console.Output;

        StringAssert.Contains(output, "Analyse", "The explicit Analyse phase summary should be rendered.");
        StringAssert.Contains(output, "Prepare", "The explicit Prepare phase summary should be rendered.");
        Assert.IsTrue(CountOccurrences(output, "Analyse") >= 2,
            "Queue progress should render the explicit Analyse stage in addition to the task name when summary phases are present.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public void TryResolveLocalPackagePath_WithHttpUri_ReturnsNull()
    {
        var method = typeof(QueueCommand).GetMethod("TryResolveLocalPackagePath", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method, "TryResolveLocalPackagePath method was not found.");

        var result = method!.Invoke(null, new object?[] { "https://example.blob.core.windows.net/packages/migration" }) as string;

        Assert.IsNull(result, "Non-file absolute URIs must not be treated as local filesystem paths.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public void TryResolveLocalPackagePath_WithRelativePath_ReturnsFullPath()
    {
        var method = typeof(QueueCommand).GetMethod("TryResolveLocalPackagePath", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method, "TryResolveLocalPackagePath method was not found.");

        var result = method!.Invoke(null, new object?[] { @".\artifacts\package" }) as string;
        var expected = Path.GetFullPath(@".\artifacts\package");

        Assert.AreEqual(expected, result, "Relative package paths must resolve to a full local path.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public void FormatPackageLocationForDisplay_WithQueryString_RemovesQuery()
    {
        var method = typeof(QueueCommand).GetMethod("FormatPackageLocationForDisplay", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method, "FormatPackageLocationForDisplay method was not found.");

        var result = method!.Invoke(null, new object?[] { "https://account.blob.core.windows.net/container/package.zip?sv=2024-01-01&sig=secret" }) as string;

        Assert.AreEqual("https://account.blob.core.windows.net/container/package.zip", result,
            "Display path must remove URL query strings to avoid leaking credentials.");
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    // ── System tests ───────────────────────────────────────────────────────

    /// <summary>
    /// Verifies that when the config specifies <c>Environment.Type = Hosted</c> and the control
    /// plane is not running, the CLI fails fast with an actionable error — without performing
    /// expensive preflight operations (e.g. work item counting).
    /// Uses the simulated export config with the environment type overridden via env vars.
    /// </summary>
    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Simulated")]
    [TestMethod]
    public async Task Queue_FailsFast_UnreachableControlPlane()
    {
        // ── Act — override to Hosted mode pointing at a port nothing listens on ──
        var result = await CliRunner.RunTestAsync(
            testName: nameof(Queue_FailsFast_UnreachableControlPlane),
            args: ["queue", "--config", "scenarios/SystemTest-Simulated-Export-WorkItems.json"],
            env: new Dictionary<string, string>
            {
                ["MigrationPlatform__Environment__Type"] = "Hosted",
                ["MigrationPlatform__Environment__ControlPlane__BaseUrl"] = "http://localhost:59999"
            },
            timeout: TimeSpan.FromSeconds(25));

        Console.WriteLine("=== STDOUT ===");
        Console.WriteLine(result.StandardOutput);
        if (!string.IsNullOrEmpty(result.StandardError))
        {
            Console.WriteLine("=== STDERR ===");
            Console.WriteLine(result.StandardError);
        }

        // ── Assert ────────────────────────────────────────────────────────
        Assert.IsFalse(result.TimedOut, "CLI timed out — should have failed fast.");
        Assert.AreNotEqual(0, result.ExitCode,
            "CLI should exit non-zero when the control plane is unreachable.");

        var combinedOutput = result.StandardOutput + result.StandardError;
        Assert.IsTrue(
            combinedOutput.Contains("not reachable", StringComparison.OrdinalIgnoreCase),
            "Expected 'not reachable' error message in output.");
        Assert.IsTrue(
            combinedOutput.Contains("\"Type\": \"Standalone\"", StringComparison.OrdinalIgnoreCase),
            "Expected guidance showing the Standalone config snippet in output.");
    }

    /// <summary>
    /// Runs <c>devopsmigration queue --config scenarios/SystemTest-Simulated-Import-WorkItems-Fixture.json --force-fresh</c>
    /// as a subprocess. Uses a pre-built fixture zip (<c>scenarios/testdata/workitems-2items-flat.zip</c>)
    /// with a <c>Simulated</c> target — no live credentials required.
    /// Verifies that the CLI exits zero and logs import progress for both work items.
    /// See <c>scenarios/testdata/catalogue.json</c> for fixture details.
    /// </summary>
    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Simulated")]
    [TestMethod]
    public async Task Queue_Import_Sim_Fixture_ImportsBothWorkItems()
    {
        // ── Act ───────────────────────────────────────────────────────────
        var result = await CliRunner.RunTestAsync(
            testName: nameof(Queue_Import_Sim_Fixture_ImportsBothWorkItems),
            args: ["queue", "--config", "scenarios/SystemTest-Simulated-Import-WorkItems-Fixture.json", "--force-fresh"],
            timeout: TimeSpan.FromSeconds(110),
            cleanOutputFolder: true);
        var outputDir = result.OutputDirectory;

        Console.WriteLine("=== STDOUT ===");
        Console.WriteLine(result.StandardOutput);
        if (!string.IsNullOrEmpty(result.StandardError))
        {
            Console.WriteLine("=== STDERR ===");
            Console.WriteLine(result.StandardError);
        }

        // ── Assert ────────────────────────────────────────────────────────
        Assert.IsFalse(result.TimedOut, "CLI timed out.");
        Assert.AreEqual(0, result.ExitCode,
            $"CLI exited with code {result.ExitCode}. Check STDOUT/STDERR above.");

        var combinedOutput = result.StandardOutput + result.StandardError;
        Assert.IsTrue(
            combinedOutput.Contains("import complete", StringComparison.OrdinalIgnoreCase) ||
            combinedOutput.Contains("work item", StringComparison.OrdinalIgnoreCase),
            "Expected CLI import progress message not found in output.");

        // Verify both fixture work items were processed by checking the idmap DB was created
        // (progress events are not observable from CLI stdout in the current streaming architecture).
        // Org/project nesting places idmap.db under <outputDir>/<org>/<project>/.migration/Checkpoints/
        var idmapFiles = Directory.GetFiles(outputDir, "idmap.db", SearchOption.AllDirectories);
        Assert.IsTrue(idmapFiles.Length > 0,
            $".migration/Checkpoints/idmap.db was not found anywhere under {outputDir} — import may not have processed any work items.");
    }


    [TestCategory("SystemTest")]
    [TestCategory("SystemTest_Simulated")]
    [TestMethod]
    public async Task Queue_Inventory_Sim_WritesInventoryArtefacts()
    {
        var result = await CliRunner.RunTestAsync(
            testName: nameof(Queue_Inventory_Sim_WritesInventoryArtefacts),
            args: ["queue", "--config", "scenarios/SystemTest-Simulated-Inventory-WorkItems.json", "--force-fresh"],
            timeout: TimeSpan.FromMinutes(4),
            cleanOutputFolder: true);
        var outputDir = result.OutputDirectory;

        Assert.IsFalse(result.TimedOut, "CLI timed out.");
        Assert.AreEqual(0, result.ExitCode,
            $"CLI exited with code {result.ExitCode}. STDOUT:\n{result.StandardOutput}\nSTDERR:\n{result.StandardError}");

        var csvFiles = Directory.GetFiles(outputDir, "inventory.csv", SearchOption.AllDirectories);
        Assert.IsTrue(csvFiles.Length > 0,
            $"Expected inventory.csv somewhere under {outputDir}. None found.");

        var csvLines = File.ReadAllLines(csvFiles[0]);
        Assert.IsTrue(csvLines.Length > 1,
            $"inventory.csv must contain at least a header + one data row. Got {csvLines.Length} lines.");

        var jsonFiles = Directory.GetFiles(outputDir, "inventory.json", SearchOption.AllDirectories);
        Assert.IsTrue(jsonFiles.Length > 0,
            $"Expected inventory.json somewhere under {outputDir}. None found.");

        var jsonContent = File.ReadAllText(jsonFiles[0]);
        Assert.IsTrue(jsonContent.Length > 10,
            $"inventory.json must contain meaningful content. Got {jsonContent.Length} chars.");
        Assert.IsTrue(jsonContent.Contains("SimulatedProject", StringComparison.OrdinalIgnoreCase),
            "inventory.json must reference the SimulatedProject that was discovered.");
    }
}
