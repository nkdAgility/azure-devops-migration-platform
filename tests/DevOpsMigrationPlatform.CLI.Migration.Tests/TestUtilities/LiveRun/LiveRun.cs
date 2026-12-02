// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using DevOpsMigrationPlatform.Abstractions.Agent.ProjectLifecycle;
using DevOpsMigrationPlatform.Abstractions.Organisations;
using DevOpsMigrationPlatform.Infrastructure.Agent.ProjectLifecycle;
using DevOpsMigrationPlatform.Infrastructure.AzureDevOps;
using DevOpsMigrationPlatform.Infrastructure.AzureDevOps.Platform.AzureDevOpsAccess;
using DevOpsMigrationPlatform.Infrastructure.AzureDevOps.ProjectLifecycle;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.TeamFoundation.Core.WebApi;
using Microsoft.TeamFoundation.Work.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.Process.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.TeamFoundation.SourceControl.WebApi;
using Microsoft.VisualStudio.Services.Common;
using Microsoft.VisualStudio.Services.Operations;
using Microsoft.VisualStudio.Services.WebApi;
using Microsoft.VisualStudio.Services.WebApi.Patch;
using Microsoft.VisualStudio.Services.WebApi.Patch.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities.LiveRun;

/// <summary>
/// The live run harness (#142). Creates this run's <c>adpe2e-&lt;run-id&gt;-src</c> and <c>-tgt</c>
/// projects, seeds the source, writes a per-run scenario copy, asserts the target and, on dispose,
/// deletes only this run's projects. Authenticates with an Entra token passed where a PAT goes;
/// never a stored PAT.
/// </summary>
public sealed class LiveRun : IAsyncDisposable
{
    /// <summary>Entra resource id for Azure DevOps.</summary>
    private const string AzureDevOpsResource = "499b84ac-1321-427f-aa17-267ca6975798";

    private readonly IProjectLifecycleService _lifecycle;
    private readonly LiveRunGuard _guard;
    private readonly string _token;
    private readonly List<ProjectLifecycleRecord> _created = new();

    private LiveRun(LiveRunEnvironment environment, string token, string storage)
    {
        Environment = environment;
        _token = token;
        StorageFolder = storage;
        _guard = new LiveRunGuard(environment.RunId);
        _guard.RequireAllowedOrganisation(environment.SourceOrganisation);
        _guard.RequireAllowedOrganisation(environment.TargetOrganisation);

        var factory = new LiveRunClientFactory();
        var processService = new LiveRunProcessService(new AzureDevOpsProjectProcessProvider(factory));
        _lifecycle = new ProjectLifecycleService(
            new ProjectLifecycleNameGenerator(),
            new AzureDevOpsProjectLifecycleProvider(factory, processService),
            NullLogger<ProjectLifecycleService>.Instance);
    }

    public LiveRunEnvironment Environment { get; }

    public string RunId => Environment.RunId;

    public string StorageFolder { get; }

    /// <summary>Seeded source items, in creation order.</summary>
    public List<LiveRunItem> Seeded { get; } = new();

    /// <summary>Environment the CLI needs: only the token, under the variable the rewritten scenario reads.</summary>
    public IDictionary<string, string> CliEnvironment => new Dictionary<string, string>
    {
        [LiveRunEnvironment.TokenVariable] = _token,
    };

    /// <summary>
    /// Starts a run: gets a token, preflights both organisations and creates both projects.
    /// Fails (never skips) with BLOCKED when the live environment is unavailable.
    /// </summary>
    public static async Task<LiveRun> StartAsync(string testName, string process = "Agile", LiveRunSides sides = LiveRunSides.Both, CancellationToken ct = default)
    {
        var environment = LiveRunEnvironment.Default(LiveRunId.ForTest(testName));
        var token = AcquireToken();
        var storage = Path.Combine(Path.GetTempPath(), "adpe2e", environment.RunId);
        Directory.CreateDirectory(storage);

        var run = new LiveRun(environment, token, storage);
        Console.WriteLine($"[LiveRun] run id {run.RunId}");
        try
        {
            // Create only what the test needs: deleted projects count toward the organisation's
            // 1000-project limit for 28 days, and the live-test organisations are shared.
            if (sides.HasFlag(LiveRunSides.Source))
                await run.CreateProjectAsync(environment.SourceOrganisation, environment.Projects.Source, process, ct);
            if (sides.HasFlag(LiveRunSides.Target))
                await run.CreateProjectAsync(environment.TargetOrganisation, environment.Projects.Target, process, ct);
            run.WriteState();
            return run;
        }
        catch
        {
            await run.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Creates <paramref name="count"/> source work items with a description and a comment each. When
    /// <paramref name="area"/> is given, creates that area under the source project and seeds into it.
    /// </summary>
    public async Task SeedWorkItemsAsync(int count = 3, string type = "User Story", string? area = null, CancellationToken ct = default)
    {
        var client = await new LiveRunClientFactory().CreateWorkItemClientAsync(Endpoint(Environment.SourceOrganisation), ct);
        string? areaPath = null;
        if (!string.IsNullOrWhiteSpace(area))
        {
            await client.CreateOrUpdateClassificationNodeAsync(
                new WorkItemClassificationNode { Name = area }, Environment.Projects.Source, TreeStructureGroup.Areas, cancellationToken: ct);
            areaPath = $"{Environment.Projects.Source}\\{area}";
        }

        for (var i = 1; i <= count; i++)
        {
            var title = $"adpe2e {RunId} item {i}";
            var description = $"Seeded by LiveRun {RunId}, item {i}.";
            var patch = new JsonPatchDocument
            {
                new JsonPatchOperation { Operation = Microsoft.VisualStudio.Services.WebApi.Patch.Operation.Add, Path = "/fields/System.Title", Value = title },
                new JsonPatchOperation { Operation = Microsoft.VisualStudio.Services.WebApi.Patch.Operation.Add, Path = "/fields/System.Description", Value = description },
            };
            if (areaPath is not null)
                patch.Add(new JsonPatchOperation { Operation = Microsoft.VisualStudio.Services.WebApi.Patch.Operation.Add, Path = "/fields/System.AreaPath", Value = areaPath });
            var created = await client.CreateWorkItemAsync(patch, Environment.Projects.Source, type, cancellationToken: ct);
            await client.AddCommentAsync(new CommentCreate { Text = $"Comment on item {i}" }, Environment.Projects.Source, created.Id!.Value, cancellationToken: ct);
            Seeded.Add(new LiveRunItem(title, new Dictionary<string, string?>
            {
                ["System.Title"] = title,
                ["System.Description"] = description,
                ["System.WorkItemType"] = type,
            }));
        }

        WriteState();
    }

    /// <summary>Copies a checked-in scenario into this run's storage folder, rewritten for this run, and verifies it.</summary>
    public string PrepareScenario(string scenarioPath)
    {
        var rewritten = LiveRunScenario.Rewrite(File.ReadAllText(scenarioPath), Environment);
        LiveRunScenario.VerifyResolved(rewritten, Environment);
        var path = Path.Combine(StorageFolder, Path.GetFileName(scenarioPath));
        File.WriteAllText(path, rewritten);
        return path;
    }

    /// <summary>
    /// Runs <c>queue</c> on a checked-in scenario (repo-relative path), rewritten for this run, and
    /// echoes the CLI output. <paramref name="adjust"/> may edit the run's copy before it runs; the
    /// copy is verified again afterwards.
    /// </summary>
    public async Task<CliRunner.TestCliResult> RunScenarioAsync(
        string testName,
        string scenario,
        TimeSpan timeout,
        bool forceFresh = true,
        Action<System.Text.Json.Nodes.JsonObject>? adjust = null,
        string command = "queue")
    {
        var config = PrepareScenario(Path.Combine(CliRunner.FindRepoRoot(), scenario.Replace('/', Path.DirectorySeparatorChar)));
        if (adjust is not null)
        {
            var root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(config))!.AsObject();
            adjust(root["MigrationPlatform"]!.AsObject());
            var text = root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
            LiveRunScenario.VerifyResolved(text, Environment);
            File.WriteAllText(config, text);
        }

        var args = forceFresh
            ? new[] { command, "--config", config, "--force-fresh" }
            : new[] { command, "--config", config };
        var result = await CliRunner.RunTestAsync(testName, args, env: CliEnvironment, timeout: timeout, cleanOutputFolder: forceFresh);
        Console.WriteLine("=== STDOUT ===");
        Console.WriteLine(result.StandardOutput);
        if (!string.IsNullOrEmpty(result.StandardError))
        {
            Console.WriteLine("=== STDERR ===");
            Console.WriteLine(result.StandardError);
        }

        return result;
    }

    /// <summary>Endpoint for one of this run's organisations, authenticated with the run's token.</summary>
    public OrganisationEndpoint EndpointFor(string organisation)
    {
        _guard.RequireAllowedOrganisation(organisation);
        return Endpoint(organisation);
    }

    /// <summary>The run's Entra token, for tests that call Azure DevOps directly. Never log it.</summary>
    public string Token => _token;

    /// <summary>Reads the target project's work items and compares them with what was seeded.</summary>
    public async Task<LiveRunVerdict> AssertTargetAsync(CancellationToken ct = default)
    {
        var target = await ReadItemsAsync(Environment.TargetOrganisation, Environment.Projects.Target, ct);
        var verdict = LiveRunAssert.Compare(Seeded, target, LiveRunAssert.MinimumFieldSample);
        Console.WriteLine($"[LiveRun] {RunId}: {verdict}");
        return verdict;
    }

    /// <summary>Counts work items in a project this run owns.</summary>
    public async Task<IReadOnlyList<LiveRunItem>> ReadItemsAsync(string organisation, string project, CancellationToken ct = default)
    {
        _guard.RequireOwnedProject(project);
        var client = await new LiveRunClientFactory().CreateWorkItemClientAsync(Endpoint(organisation), ct);
        var result = await client.QueryByWiqlAsync(
            new Wiql { Query = $"SELECT [System.Id] FROM WorkItems WHERE [System.TeamProject] = '{project}' ORDER BY [System.Id]" },
            project, cancellationToken: ct);
        var ids = result.WorkItems.Select(w => w.Id).ToArray();
        if (ids.Length == 0)
            return Array.Empty<LiveRunItem>();

        var fields = new[] { "System.Title", "System.Description", "System.WorkItemType" };
        var items = await client.GetWorkItemsAsync(ids, fields, cancellationToken: ct);
        return items.Select(w => new LiveRunItem(
            (string)w.Fields["System.Title"],
            fields.ToDictionary(f => f, f => w.Fields.TryGetValue(f, out var v) ? v?.ToString() : null))).ToList();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var record in Enumerable.Reverse(_created))
        {
            try
            {
                // Azure DevOps Services refuses hard deletes (VS800076). Deleted projects stay in the
                // recycle bin until the service purges them (28 days); run ids are unique, so names never collide.
                await DeleteAsync(record, CancellationToken.None);
                Console.WriteLine($"[LiveRun] deleted {record.ProjectName}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LiveRun] cleanup of {record.ProjectName} failed: {ex.Message}");
            }
        }

        _created.Clear();
    }

    /// <summary>Fails unless neither of this run's projects is still live (deleted projects wait in the recycle bin).</summary>
    public async Task AssertCleanedUpAsync(CancellationToken ct = default)
    {
        var factory = new LiveRunClientFactory();
        foreach (var (organisation, project) in new[]
                 {
                     (Environment.SourceOrganisation, Environment.Projects.Source),
                     (Environment.TargetOrganisation, Environment.Projects.Target),
                 })
        {
            var client = await factory.CreateProjectClientAsync(Endpoint(organisation), ct);
            var live = await client.GetProjects(ProjectState.WellFormed);
            Assert.IsFalse(live.Any(p => p.Name == project), $"{project} still exists in {organisation}");
        }

        Console.WriteLine($"[LiveRun] {RunId}: no adpe2e-{RunId}-* projects left");
    }

    private async Task CreateProjectAsync(string organisation, string project, string process, CancellationToken ct)
    {
        _guard.RequireOwnedProject(project);
        var record = await _lifecycle.CreateAsync(new ProjectLifecycleContext
        {
            RunId = RunId,
            ConnectorType = "AzureDevOpsServices",
            ProjectName = project,
            ProcessName = process,
            Endpoint = Endpoint(organisation),
        }, ct);

        if (record.CreateResult != ProjectLifecycleCreateResult.Succeeded)
            Assert.Fail($"BLOCKED — live environment unavailable: could not create {project} in {organisation}: {record.CreateFailureReason}");

        _created.Add(record);
        Console.WriteLine($"[LiveRun] created {project} in {organisation}");
    }

    private async Task DeleteAsync(ProjectLifecycleRecord record, CancellationToken ct)
    {
        _guard.RequireOwnedProject(record.ProjectName);
        var organisation = record.ProjectName == Environment.Projects.Source
            ? Environment.SourceOrganisation
            : Environment.TargetOrganisation;
        var factory = new LiveRunClientFactory();
        var projects = await factory.CreateProjectClientAsync(Endpoint(organisation), ct);
        var operations = await factory.CreateOperationsClientAsync(Endpoint(organisation), ct);
        TeamProject existing;
        try
        {
            existing = await projects.GetProject(record.ProjectName);
        }
        catch (Exception ex) when (ex.Message.Contains("does not exist", StringComparison.OrdinalIgnoreCase) ||
                                   ex.Message.Contains("TF200016", StringComparison.Ordinal))
        {
            return;
        }

        var queued = await projects.QueueDeleteProject(existing.Id, hardDelete: false);
        for (var i = 0; i < 120; i++)
        {
            var op = await operations.GetOperation(queued.Id, cancellationToken: ct);
            if (op.Completed)
            {
                if (op.Status != OperationStatus.Succeeded)
                    throw new InvalidOperationException($"Delete of {record.ProjectName} ended {op.Status}: {op.ResultMessage}");
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }

        throw new TimeoutException($"Delete of {record.ProjectName} did not finish.");
    }

    private void WriteState()
    {
        var state = new
        {
            RunId,
            Environment.SourceOrganisation,
            SourceProject = Environment.Projects.Source,
            Environment.TargetOrganisation,
            TargetProject = Environment.Projects.Target,
            Seeded = Seeded.Select(s => s.Title),
        };
        File.WriteAllText(Path.Combine(StorageFolder, "state.local.json"),
            JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
    }

    private OrganisationEndpoint Endpoint(string organisation) => new()
    {
        Type = "AzureDevOpsServices",
        ResolvedUrl = organisation,
        Authentication = new OrganisationEndpointAuthentication
        {
            Type = AuthenticationType.AccessToken,
            ResolvedAccessToken = _token,
        },
    };

    /// <summary>
    /// Uses <see cref="LiveRunEnvironment.TokenVariable"/> when CI has set it from OIDC; otherwise asks
    /// <c>az</c> for a fresh token from the developer's own <c>az login</c>.
    /// </summary>
    internal static string AcquireToken()
    {
        var fromEnv = System.Environment.GetEnvironmentVariable(LiveRunEnvironment.TokenVariable);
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

            using var p = System.Diagnostics.Process.Start(psi)!;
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
        catch (Exception)
        {
            // fall through to BLOCKED
        }

        Assert.Fail($"BLOCKED — live environment unavailable: no Entra token. Set {LiveRunEnvironment.TokenVariable} (CI, OIDC) or run 'az login'.");
        return null!;
    }
}

/// <summary>SDK clients authenticated with the run's Entra token, sent where a PAT goes.</summary>
internal sealed class LiveRunClientFactory : IAzureDevOpsClientFactory
{
    public Task<ProjectHttpClient> CreateProjectClientAsync(OrganisationEndpoint endpoint, CancellationToken cancellationToken = default)
        => Connect(endpoint).GetClientAsync<ProjectHttpClient>(cancellationToken);

    public Task<WorkItemTrackingHttpClient> CreateWorkItemClientAsync(OrganisationEndpoint endpoint, CancellationToken cancellationToken = default)
        => Connect(endpoint).GetClientAsync<WorkItemTrackingHttpClient>(cancellationToken);

    public Task<GitHttpClient> CreateGitClientAsync(OrganisationEndpoint endpoint, CancellationToken cancellationToken = default)
        => Connect(endpoint).GetClientAsync<GitHttpClient>(cancellationToken);

    public Task<TeamHttpClient> CreateTeamClientAsync(OrganisationEndpoint endpoint, CancellationToken cancellationToken = default)
        => Connect(endpoint).GetClientAsync<TeamHttpClient>(cancellationToken);

    public Task<WorkHttpClient> CreateWorkClientAsync(OrganisationEndpoint endpoint, CancellationToken cancellationToken = default)
        => Connect(endpoint).GetClientAsync<WorkHttpClient>(cancellationToken);

    public Task<OperationsHttpClient> CreateOperationsClientAsync(OrganisationEndpoint endpoint, CancellationToken cancellationToken = default)
        => Connect(endpoint).GetClientAsync<OperationsHttpClient>(cancellationToken);

    public Task<WorkItemTrackingProcessHttpClient> CreateProcessClientAsync(OrganisationEndpoint endpoint, CancellationToken cancellationToken = default)
        => Connect(endpoint).GetClientAsync<WorkItemTrackingProcessHttpClient>(cancellationToken);

    public Task<Microsoft.VisualStudio.Services.Identity.Client.IdentityHttpClient> CreateIdentityClientAsync(OrganisationEndpoint endpoint, CancellationToken cancellationToken = default)
        => Connect(endpoint).GetClientAsync<Microsoft.VisualStudio.Services.Identity.Client.IdentityHttpClient>(cancellationToken);

    private static VssConnection Connect(OrganisationEndpoint endpoint) =>
        new(new Uri(endpoint.ResolvedUrl), new VssBasicCredential(string.Empty, endpoint.Authentication.ResolvedAccessToken));
}

/// <summary>Resolves the process for Azure DevOps project creation.</summary>
internal sealed class LiveRunProcessService(IProjectProcessProvider provider) : IProjectProcessService
{
    public Task<string> ResolveProcessTypeIdAsync(ProjectLifecycleContext context, CancellationToken cancellationToken)
        => provider.ResolveProcessTypeIdAsync(context, cancellationToken);
}

/// <summary>Which of a run's two projects to create.</summary>
[Flags]
public enum LiveRunSides
{
    Source = 1,
    Target = 2,
    Both = Source | Target,
}
