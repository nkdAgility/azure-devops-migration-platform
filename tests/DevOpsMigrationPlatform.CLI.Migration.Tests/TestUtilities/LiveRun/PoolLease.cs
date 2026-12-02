// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.TeamFoundation.SourceControl.WebApi;
using Microsoft.VisualStudio.Services.Common;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities.LiveRun;

// The shared scratch-project pool's lease, mirroring ADMT's tools/e2e/E2EPool.ps1 and
// E2EPoolLeaseStore.GitRef.ps1 (nkdAgility/azure-devops-migration-tools). Martin, 2026-12-02: ADMP
// shares ADMT's amte2e pool, so both harnesses must write and honour the same records.

/// <summary>Free, Held, Expired or Orphaned, by ADMT's rules.</summary>
public enum PoolLeaseState
{
    Free,
    Held,
    Expired,
    Orphaned,
}

/// <summary>Who holds a lease: machine, owner process id and run.</summary>
public sealed record PoolOwner(string Machine, string Pid, string Run)
{
    public string Token => $"{Machine}|{Pid}|{Run}";

    /// <summary>This process, with a fresh run id.</summary>
    public static PoolOwner Current() =>
        new(Environment.MachineName, Environment.ProcessId.ToString(CultureInfo.InvariantCulture), Guid.NewGuid().ToString("N").Substring(0, 12));
}

/// <summary>One lease record: ADMT's <c>slot=NN;project=..;machine=..;pid=..;run=..;item=..;claimed=..;expires=..</c>.</summary>
public sealed record PoolLease(
    int Slot,
    string ProjectId,
    string Machine,
    string Pid,
    string Run,
    string Item,
    DateTimeOffset Claimed,
    DateTimeOffset Expires,
    string Label = "")
{
    public string Token => $"{Machine}|{Pid}|{Run}";

    public string Format()
    {
        var text = string.Format(
            CultureInfo.InvariantCulture,
            "slot={0:D2};project={1};machine={2};pid={3};run={4};item={5}",
            Slot, ProjectId, Machine, Pid, Run, Item);
        if (!string.IsNullOrEmpty(Label))
            text += $";label={Label}";
        return text + $";claimed={Claimed.UtcDateTime.ToString("o", CultureInfo.InvariantCulture)};expires={Expires.UtcDateTime.ToString("o", CultureInfo.InvariantCulture)}";
    }

    /// <summary>Null for unreadable text, never an error, so one bad lease never stops a scan.</summary>
    public static PoolLease? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var h = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in text.Split(';'))
        {
            var i = kv.IndexOf('=');
            if (i > 0)
                h[kv.Substring(0, i).Trim()] = kv.Substring(i + 1).Trim();
        }

        string V(string key) => h.TryGetValue(key, out var v) ? v : string.Empty;

        if (!int.TryParse(V("slot"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var slot) || slot <= 0)
            return null;
        if (!DateTimeOffset.TryParse(V("expires"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var expires))
            return null;
        var claimed = DateTimeOffset.UtcNow;
        if (h.TryGetValue("claimed", out var c) && !DateTimeOffset.TryParse(c, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out claimed))
            return null;

        return new PoolLease(
            slot,
            V("project"),
            V("machine"),
            V("pid"),
            V("run"),
            V("item"),
            claimed.ToUniversalTime(),
            expires.ToUniversalTime(),
            V("label"));
    }

    /// <summary>
    /// On this machine the owner process decides: running means Held even past expiry, gone means Orphaned.
    /// Elsewhere the expiry decides.
    /// </summary>
    public PoolLeaseState StateAt(DateTimeOffset now, string thisMachine, Func<int, bool> processIsRunning)
    {
        if (string.Equals(Machine, thisMachine, StringComparison.OrdinalIgnoreCase)
            && int.TryParse(Pid, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pid))
            return processIsRunning(pid) ? PoolLeaseState.Held : PoolLeaseState.Orphaned;

        return Expires < now ? PoolLeaseState.Expired : PoolLeaseState.Held;
    }
}

/// <summary>A lease record as stored: the slot, the version read (for compare-and-swap) and its text.</summary>
public sealed record PoolLeaseRecord(int Slot, string ObjectId, string Text);

/// <summary>
/// ADMT's store contract. Create, replace and delete are compare-and-swap: false when another run won,
/// an exception when Azure DevOps is unavailable.
/// </summary>
public interface IPoolLeaseStore
{
    Task<IReadOnlyList<PoolLeaseRecord>> ReadAllAsync(CancellationToken ct = default);
    Task<bool> TryCreateAsync(int slot, string text, CancellationToken ct = default);
    Task<bool> TryReplaceAsync(int slot, string objectId, string text, CancellationToken ct = default);
    Task<bool> TryDeleteAsync(int slot, string objectId, CancellationToken ct = default);
}

/// <summary>Claim, renew, release and reclaim on a lease store, by ADMT's rules.</summary>
public sealed class PoolLeases(IPoolLeaseStore store, PoolOwner owner, Func<DateTimeOffset> clock)
{
    public static readonly TimeSpan LeaseLength = TimeSpan.FromHours(2);
    public static readonly TimeSpan RenewMargin = TimeSpan.FromMinutes(15);

    public PoolOwner Owner => owner;

    public async Task<(PoolLease Lease, PoolLeaseRecord Record)?> GetWithRecordAsync(string projectId, CancellationToken ct = default)
    {
        foreach (var record in await store.ReadAllAsync(ct))
        {
            var lease = PoolLease.Parse(record.Text);
            if (lease is not null && lease.ProjectId == projectId)
                return (lease, record);
        }

        return null;
    }

    public async Task<PoolLease?> GetAsync(string projectId, CancellationToken ct = default) =>
        (await GetWithRecordAsync(projectId, ct))?.Lease;

    /// <summary>Creating the slot's record is the claim; the store refuses a second one. True when this run won.</summary>
    public async Task<bool> TryClaimAsync(int slot, string projectId, string item, string label, CancellationToken ct = default)
    {
        var now = clock();
        var lease = new PoolLease(slot, projectId, owner.Machine, owner.Pid, owner.Run, item, now, now + LeaseLength, label);
        if (!await store.TryCreateAsync(slot, lease.Format(), ct))
            return false;

        var held = await GetAsync(projectId, ct)
            ?? throw new InvalidOperationException($"Claimed slot {slot:D2}, but its lease does not read back.");
        return held.Token == owner.Token;
    }

    /// <summary>Fails unless this run still holds the project. Call before every destructive step.</summary>
    public async Task<(PoolLease Lease, PoolLeaseRecord Record)> AssertHeldAsync(string projectId, CancellationToken ct = default)
    {
        var found = await GetWithRecordAsync(projectId, ct);
        if (found is null || found.Value.Lease.Token != owner.Token)
            throw new InvalidOperationException($"Lease lost on project {projectId}: it is now held by {found?.Lease.Token ?? "nobody"}.");
        return found.Value;
    }

    /// <summary>Extends this run's lease by a compare-and-swap, then reads it back (ADMT's Set-E2EPoolLease).</summary>
    public async Task<PoolLease> RenewAsync(string projectId, CancellationToken ct = default)
    {
        var (lease, record) = await AssertHeldAsync(projectId, ct);
        var now = clock();
        if (lease.Expires < now + RenewMargin)
            throw new InvalidOperationException($"Lease on project {projectId} expires at {lease.Expires:o}, within {RenewMargin.TotalMinutes} minutes; it is not renewed, as another run may take it.");

        var renewed = lease with { Expires = now + LeaseLength };
        if (!await store.TryReplaceAsync(record.Slot, record.ObjectId, renewed.Format(), ct))
            throw new InvalidOperationException($"Lease lost on project {projectId}: the renewal did not hold.");

        return (await AssertHeldAsync(projectId, ct)).Lease;
    }

    /// <summary>Gives the project back: deletes this run's lease only.</summary>
    public async Task ReleaseAsync(string projectId, CancellationToken ct = default)
    {
        var (_, record) = await AssertHeldAsync(projectId, ct);
        if (!await store.TryDeleteAsync(record.Slot, record.ObjectId, ct))
            throw new InvalidOperationException($"Lease lost on project {projectId}: the release did not hold.");
    }

    /// <summary>Deletes another run's lease only if it is still exactly the one read and is Expired or Orphaned.</summary>
    public async Task<bool> TryReclaimStaleAsync(string projectId, string thisMachine, Func<int, bool> processIsRunning, CancellationToken ct = default)
    {
        var found = await GetWithRecordAsync(projectId, ct);
        if (found is null)
            return true;

        var state = found.Value.Lease.StateAt(clock(), thisMachine, processIsRunning);
        if (state is not (PoolLeaseState.Expired or PoolLeaseState.Orphaned))
            return false;

        return await store.TryDeleteAsync(found.Value.Record.Slot, found.Value.Record.ObjectId, ct);
    }
}

/// <summary>
/// ADMT's Git-ref lease store: repo <c>amte2e-pool-leases</c> in the reserved project <c>amte2e-pool-01</c>,
/// one branch <c>refs/heads/lease/NN</c> per slot, the lease text as the tip commit's message and
/// <c>lease.txt</c>. Every write is a compare-and-swap the service enforces.
/// </summary>
public sealed class GitRefPoolLeaseStore(GitHttpClient git, Guid repositoryId) : IPoolLeaseStore
{
    public const string StoreProject = "amte2e-pool-01";
    public const string StoreRepository = "amte2e-pool-leases";
    private const string ZeroId = "0000000000000000000000000000000000000000";

    public static string BranchFor(int slot) => string.Format(CultureInfo.InvariantCulture, "refs/heads/lease/{0:D2}", slot);

    public static async Task<GitRefPoolLeaseStore> OpenAsync(GitHttpClient git, CancellationToken ct = default)
    {
        var repo = await git.GetRepositoryAsync(StoreProject, StoreRepository, cancellationToken: ct);
        return new GitRefPoolLeaseStore(git, repo.Id);
    }

    public async Task<IReadOnlyList<PoolLeaseRecord>> ReadAllAsync(CancellationToken ct = default)
    {
        var refs = await git.GetRefsAsync(repositoryId, filter: "heads/lease/", cancellationToken: ct);
        var records = new List<PoolLeaseRecord>();
        foreach (var r in refs)
        {
            var m = System.Text.RegularExpressions.Regex.Match(r.Name, @"^refs/heads/lease/(\d{2})$");
            if (!m.Success)
                continue;
            var commit = await git.GetCommitAsync(r.ObjectId, repositoryId, cancellationToken: ct);
            records.Add(new PoolLeaseRecord(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), r.ObjectId, (commit.Comment ?? string.Empty).Trim()));
        }

        return records;
    }

    public Task<bool> TryCreateAsync(int slot, string text, CancellationToken ct = default) =>
        PushAsync(slot, ZeroId, text, VersionControlChangeType.Add, ct);

    public Task<bool> TryReplaceAsync(int slot, string objectId, string text, CancellationToken ct = default) =>
        PushAsync(slot, objectId, text, VersionControlChangeType.Edit, ct);

    public async Task<bool> TryDeleteAsync(int slot, string objectId, CancellationToken ct = default)
    {
        try
        {
            var result = await git.UpdateRefsAsync(
                [new GitRefUpdate { Name = BranchFor(slot), OldObjectId = objectId, NewObjectId = ZeroId }],
                repositoryId, cancellationToken: ct);
            return result.FirstOrDefault()?.Success ?? false;
        }
        catch (VssServiceException ex) when (IsLostRace(ex))
        {
            return false;
        }
    }

    private async Task<bool> PushAsync(int slot, string oldObjectId, string text, VersionControlChangeType change, CancellationToken ct)
    {
        var push = new GitPush
        {
            RefUpdates = [new GitRefUpdate { Name = BranchFor(slot), OldObjectId = oldObjectId }],
            Commits =
            [
                new GitCommitRef
                {
                    Comment = text,
                    Changes =
                    [
                        new GitChange
                        {
                            ChangeType = change,
                            Item = new GitItem { Path = "/lease.txt" },
                            NewContent = new ItemContent { Content = text, ContentType = ItemContentType.RawText },
                        },
                    ],
                },
            ],
        };

        try
        {
            await git.CreatePushAsync(push, repositoryId, cancellationToken: ct);
            return true;
        }
        catch (VssServiceException ex) when (IsLostRace(ex))
        {
            return false;
        }
    }

    // ADMT's Test-E2EPoolLeaseConflict: these mean another run won; anything else is a real failure.
    private static bool IsLostRace(VssServiceException ex) =>
        System.Text.RegularExpressions.Regex.IsMatch(ex.Message, "TF401028|TF401035|TF400999|already exists|has been updated");
}

/// <summary>In-memory store with the same compare-and-swap rules, for unit tests.</summary>
public sealed class InMemoryPoolLeaseStore : IPoolLeaseStore
{
    private readonly Dictionary<int, PoolLeaseRecord> _records = new();
    private int _version;

    public Task<IReadOnlyList<PoolLeaseRecord>> ReadAllAsync(CancellationToken ct = default)
    {
        lock (_records)
            return Task.FromResult<IReadOnlyList<PoolLeaseRecord>>(_records.Values.ToList());
    }

    public Task<bool> TryCreateAsync(int slot, string text, CancellationToken ct = default)
    {
        lock (_records)
        {
            if (_records.ContainsKey(slot))
                return Task.FromResult(false);
            _records[slot] = new PoolLeaseRecord(slot, NextId(), text);
            return Task.FromResult(true);
        }
    }

    public Task<bool> TryReplaceAsync(int slot, string objectId, string text, CancellationToken ct = default)
    {
        lock (_records)
        {
            if (!_records.TryGetValue(slot, out var current) || current.ObjectId != objectId)
                return Task.FromResult(false);
            _records[slot] = new PoolLeaseRecord(slot, NextId(), text);
            return Task.FromResult(true);
        }
    }

    public Task<bool> TryDeleteAsync(int slot, string objectId, CancellationToken ct = default)
    {
        lock (_records)
        {
            if (!_records.TryGetValue(slot, out var current) || current.ObjectId != objectId)
                return Task.FromResult(false);
            _records.Remove(slot);
            return Task.FromResult(true);
        }
    }

    private string NextId() => (++_version).ToString("D40", CultureInfo.InvariantCulture);
}
