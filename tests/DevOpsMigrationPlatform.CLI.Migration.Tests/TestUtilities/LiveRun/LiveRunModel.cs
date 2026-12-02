// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities.LiveRun;

/// <summary>Run ids per live-test-environment.md §4.</summary>
public static class LiveRunId
{
    /// <summary>Environment variable CI sets to <c>&lt;issue&gt;-&lt;invocation-id&gt;</c>.</summary>
    public const string Variable = "LIVE_RUN_ID";

    public static string Manual(string issue, string user, DateTimeOffset now) =>
        $"{issue}-m-{user}-{now.UtcDateTime.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture)}";

    /// <summary>
    /// Returns <see cref="Variable"/> when set; otherwise a manual id for this test, unique to the second
    /// so that two tests in one run never share projects.
    /// </summary>
    public static string ForTest(string testName)
    {
        var fromEnv = Environment.GetEnvironmentVariable(Variable);
        var suffix = Sanitize(testName);
        if (suffix.Length > 12) suffix = suffix.Substring(0, 12);
        var stamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        return string.IsNullOrWhiteSpace(fromEnv)
            ? $"local-m-{Sanitize(Environment.UserName)}-{stamp}-{suffix}"
            : $"{Sanitize(fromEnv!)}-{suffix}";
    }

    private static string Sanitize(string value) =>
        Regex.Replace(value.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
}

/// <summary>The two projects a run owns.</summary>
public sealed record LiveRunProjects(string RunId)
{
    public const string Prefix = "adpe2e-";
    public string Source => $"{Prefix}{RunId}-src";
    public string Target => $"{Prefix}{RunId}-tgt";
}

/// <summary>Where a run lives and how it authenticates. The token itself is never stored here.</summary>
public sealed record LiveRunEnvironment(string RunId, string SourceOrganisation, string TargetOrganisation)
{
    public const string SourceOrganisationDefault = "https://dev.azure.com/nkdagility-adomt-source";
    public const string TargetOrganisationDefault = "https://dev.azure.com/nkdagility-adomt-target";

    /// <summary>Environment variable the CLI process reads the Entra token from.</summary>
    public const string TokenVariable = "LIVE_RUN_TOKEN";

    public LiveRunProjects Projects { get; } = new(RunId);

    public static LiveRunEnvironment Default(string runId) =>
        new(runId, SourceOrganisationDefault, TargetOrganisationDefault);
}

/// <summary>Prefix and organisation guards (live-test-environment.md §5).</summary>
public sealed class LiveRunGuard(string runId)
{
    private static readonly string[] AllowedOrganisations =
    [
        LiveRunEnvironment.SourceOrganisationDefault,
        LiveRunEnvironment.TargetOrganisationDefault,
    ];

    public void RequireOwnedProject(string projectName)
    {
        var owned = $"{LiveRunProjects.Prefix}{runId}-";
        if (!projectName.StartsWith(owned, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Refusing to touch project '{projectName}': this run may create or delete only '{owned}*'.");
    }

    public void RequireAllowedOrganisation(string organisationUrl)
    {
        var normalised = organisationUrl.TrimEnd('/');
        if (!AllowedOrganisations.Contains(normalised, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Refusing organisation '{organisationUrl}': live runs may use only {string.Join(", ", AllowedOrganisations)}.");
    }
}

/// <summary>Per-run scenario copies (live-test-environment.md §4).</summary>
public static class LiveRunScenario
{
    private static readonly string[] SharedEnvironmentMarkers =
        ["AZDEVOPS_SYSTEM_TEST_", "$ENV:SOURCE_", "$ENV:TARGET_"];

    /// <summary>Rewrites every endpoint of a checked-in scenario so it points only at this run.</summary>
    public static string Rewrite(string scenarioJson, LiveRunEnvironment run)
    {
        var root = JsonNode.Parse(scenarioJson)!.AsObject();
        var platform = root["MigrationPlatform"]!.AsObject();
        // Scenarios name the projects "SourceProject" and "TargetProject" in paths and mappings.
        var renames = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["SourceProject"] = run.Projects.Source,
            ["TargetProject"] = run.Projects.Target,
        };

        RewriteEndpoint(platform["Source"] as JsonObject, run.SourceOrganisation, run.Projects.Source, renames);
        RewriteEndpoint(platform["Target"] as JsonObject, run.TargetOrganisation, run.Projects.Target, renames);

        // Inventory and Dependencies scenarios list organisations instead of Source/Target.
        if (platform["Organisations"] is JsonArray organisations)
        {
            foreach (var org in organisations.OfType<JsonObject>())
            {
                if (org["Projects"] is JsonArray projects)
                {
                    foreach (var p in projects)
                    {
                        var name = p?.GetValue<string>();
                        if (!string.IsNullOrWhiteSpace(name))
                            renames[name!] = run.Projects.Source;
                    }

                    org["Projects"] = new JsonArray(run.Projects.Source);
                }

                org["Url"] = run.SourceOrganisation;
                if (org["Authentication"] is JsonObject auth)
                {
                    auth["Type"] = "AccessToken";
                    auth["AccessToken"] = $"$ENV:{LiveRunEnvironment.TokenVariable}";
                }
            }
        }

        ReplaceInStrings(root, renames);

        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    /// <summary>Fails when a resolved config could reach anything but this run's projects.</summary>
    public static void VerifyResolved(string resolvedJson, LiveRunEnvironment run)
    {
        foreach (var marker in SharedEnvironmentMarkers)
        {
            if (resolvedJson.Contains(marker, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Resolved config still references the shared environment ('{marker}').");
        }

        var guard = new LiveRunGuard(run.RunId);
        foreach (Match m in Regex.Matches(resolvedJson, @"https?://dev\.azure\.com/[A-Za-z0-9-]+/?"))
            guard.RequireAllowedOrganisation(m.Value);

        foreach (Match m in Regex.Matches(resolvedJson, @"adpe2e-[A-Za-z0-9-]+?-(src|tgt)\b"))
        {
            if (m.Value != run.Projects.Source && m.Value != run.Projects.Target)
                throw new InvalidOperationException($"Resolved config references '{m.Value}', which belongs to another run.");
        }
    }

    private static void RewriteEndpoint(JsonObject? endpoint, string url, string project, Dictionary<string, string> renames)
    {
        if (endpoint is null)
            return;

        var oldProject = endpoint["Project"]?.GetValue<string>();
        if (!string.IsNullOrWhiteSpace(oldProject) && !oldProject!.StartsWith("$ENV:", StringComparison.Ordinal))
            renames[oldProject] = project;

        endpoint["Url"] = url;
        endpoint["Project"] = project;
        if (endpoint["Authentication"] is JsonObject auth)
        {
            auth["Type"] = "AccessToken";
            auth["AccessToken"] = $"$ENV:{LiveRunEnvironment.TokenVariable}";
        }
    }

    private static void ReplaceInStrings(JsonNode? node, IReadOnlyDictionary<string, string> renames)
    {
        if (renames.Count == 0)
            return;

        switch (node)
        {
            case JsonObject obj:
                foreach (var key in obj.Select(p => p.Key).ToList())
                {
                    if (obj[key] is JsonValue v && v.TryGetValue<string>(out var s))
                        obj[key] = Replace(s, renames);
                    else
                        ReplaceInStrings(obj[key], renames);
                }
                break;
            case JsonArray arr:
                for (var i = 0; i < arr.Count; i++)
                {
                    if (arr[i] is JsonValue v && v.TryGetValue<string>(out var s))
                        arr[i] = Replace(s, renames);
                    else
                        ReplaceInStrings(arr[i], renames);
                }
                break;
        }
    }

    private static string Replace(string value, IReadOnlyDictionary<string, string> renames)
    {
        foreach (var (from, to) in renames)
            value = value.Replace(from, to, StringComparison.Ordinal);
        return value;
    }
}

/// <summary>One work item as seen by the assert step, keyed by title.</summary>
public sealed record LiveRunItem(string Title, IReadOnlyDictionary<string, string?> Fields);

/// <summary>Structured verdict of the assert step (live-test-environment.md §6, checks 2 and 3).</summary>
public sealed record LiveRunVerdict(int SourceCount, int TargetCount, int ItemsCheckedFieldByField, IReadOnlyList<string> Failures)
{
    public bool Passed => Failures.Count == 0;

    public override string ToString() =>
        $"counts {SourceCount}/{TargetCount}, {ItemsCheckedFieldByField} items checked field by field, " +
        (Passed ? "passed" : "failed: " + string.Join("; ", Failures));
}

public static class LiveRunAssert
{
    public const int MinimumFieldSample = 3;

    public static LiveRunVerdict Compare(IReadOnlyList<LiveRunItem> source, IReadOnlyList<LiveRunItem> target, int sampleSize)
    {
        var failures = new List<string>();
        if (source.Count != target.Count)
            failures.Add($"count: source {source.Count}, target {target.Count}");

        var byTitle = target.GroupBy(t => t.Title, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var checkedCount = 0;
        foreach (var item in source.Take(Math.Max(sampleSize, MinimumFieldSample)))
        {
            if (!byTitle.TryGetValue(item.Title, out var match))
            {
                failures.Add($"'{item.Title}': missing on target");
                continue;
            }

            foreach (var (field, expected) in item.Fields)
            {
                match.Fields.TryGetValue(field, out var actual);
                if (!string.Equals(expected, actual, StringComparison.Ordinal))
                    failures.Add($"'{item.Title}' {field}: source '{expected}', target '{actual}'");
            }

            checkedCount++;
        }

        if (checkedCount < MinimumFieldSample && failures.Count == 0)
            failures.Add($"only {checkedCount} items could be checked field by field; at least {MinimumFieldSample} are required");

        return new LiveRunVerdict(source.Count, target.Count, checkedCount, failures);
    }
}
