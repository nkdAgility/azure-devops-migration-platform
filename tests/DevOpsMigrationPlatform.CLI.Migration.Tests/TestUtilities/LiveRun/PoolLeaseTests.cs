// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.CLI.Migration.Tests.TestUtilities.LiveRun;

/// <summary>
/// The shared scratch-project pool's lease (Martin, 2026-12-02: ADMP shares ADMT's amte2e pool). ADMP
/// must read and write exactly the records ADMT's tools/e2e/E2EPool.ps1 writes, through the same
/// compare-and-swap on refs/heads/lease/NN, so either harness can see and reclaim the other's leases.
/// </summary>
[TestClass]
[TestCategory("CodeTest")]
[TestCategory("UnitTests")]
public class PoolLeaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 15, 0, 0, TimeSpan.Zero);

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Parse_ReadsAdmtLeaseText()
    {
        // Exactly what ADMT's ConvertTo-E2EPoolLease writes.
        const string text = "slot=07;project=6f1c0000-0000-0000-0000-000000000001;machine=BUILD01;pid=4242;run=abc123def456;item=3359;claimed=2026-12-02T14:00:00.0000000Z;expires=2026-12-02T16:00:00.0000000Z";

        var lease = PoolLease.Parse(text)!;

        Assert.AreEqual(7, lease.Slot);
        Assert.AreEqual("6f1c0000-0000-0000-0000-000000000001", lease.ProjectId);
        Assert.AreEqual("BUILD01", lease.Machine);
        Assert.AreEqual("4242", lease.Pid);
        Assert.AreEqual("abc123def456", lease.Run);
        Assert.AreEqual("3359", lease.Item);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 2, 16, 0, 0, TimeSpan.Zero), lease.Expires);
        Assert.AreEqual("BUILD01|4242|abc123def456", lease.Token);
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Format_RoundTripsInAdmtOrder()
    {
        var lease = new PoolLease(3, "pid-1", "MACHINE", "10", "run1", "admp#176", Now, Now.AddHours(2), Label: "adpe2e-176-x-tgt");

        var text = lease.Format();

        StringAssert.StartsWith(text, "slot=03;project=pid-1;machine=MACHINE;pid=10;run=run1;item=admp#176;");
        Assert.AreEqual(lease, PoolLease.Parse(text));
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Parse_ReturnsNullForUnreadableText_SoOneBadLeaseNeverStopsAScan()
    {
        Assert.IsNull(PoolLease.Parse("slot=xx;expires=2026-12-02T16:00:00Z"));
        Assert.IsNull(PoolLease.Parse("slot=01;expires=not-a-date"));
        Assert.IsNull(PoolLease.Parse(""));
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void State_FollowsAdmtRules()
    {
        var other = new PoolLease(1, "p", "OTHER", "1", "r", "", Now, Now.AddMinutes(30));
        Assert.AreEqual(PoolLeaseState.Held, other.StateAt(Now, "HERE", _ => false));
        Assert.AreEqual(PoolLeaseState.Expired, other.StateAt(Now.AddHours(1), "HERE", _ => false));

        var mineAlive = other with { Machine = "HERE", Pid = "99" };
        Assert.AreEqual(PoolLeaseState.Held, mineAlive.StateAt(Now.AddHours(5), "HERE", pid => pid == 99),
            "a running owner on this machine holds the project even past expiry");
        Assert.AreEqual(PoolLeaseState.Orphaned, mineAlive.StateAt(Now, "HERE", _ => false),
            "a dead owner on this machine frees the project whatever its expiry");
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public async Task Claim_ExactlyOneTakerWins()
    {
        var store = new InMemoryPoolLeaseStore();
        var a = new PoolLeases(store, new PoolOwner("M", "1", "runA"), () => Now);
        var b = new PoolLeases(store, new PoolOwner("M", "2", "runB"), () => Now);

        var first = await a.TryClaimAsync(4, "proj-4", "admp#176", "label");
        var second = await b.TryClaimAsync(4, "proj-4", "admp#176", "label");

        Assert.IsTrue(first);
        Assert.IsFalse(second);
        Assert.AreEqual("M|1|runA", (await a.GetAsync("proj-4"))!.Token);
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public async Task Renew_FailsWhenAnotherRunTookTheProject()
    {
        var store = new InMemoryPoolLeaseStore();
        var clock = Now;
        var a = new PoolLeases(store, new PoolOwner("X", "1", "runA"), () => clock);
        var b = new PoolLeases(store, new PoolOwner("Y", "2", "runB"), () => clock);
        Assert.IsTrue(await a.TryClaimAsync(2, "proj-2", "", ""));

        // runA's lease expires; runB reclaims and takes the slot.
        clock = Now.AddHours(3);
        Assert.IsTrue(await b.TryReclaimStaleAsync("proj-2", "HERE", _ => false));
        Assert.IsTrue(await b.TryClaimAsync(2, "proj-2", "", ""));

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => a.RenewAsync("proj-2"));
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public async Task Renew_ExtendsTheLease_AndReadsItBack()
    {
        var store = new InMemoryPoolLeaseStore();
        var clock = Now;
        var a = new PoolLeases(store, new PoolOwner("X", "1", "runA"), () => clock);
        Assert.IsTrue(await a.TryClaimAsync(1, "proj-1", "admp-176", ""));

        clock = Now.AddHours(1);
        var renewed = await a.RenewAsync("proj-1");

        Assert.AreEqual(Now.AddHours(3), renewed.Expires);
        Assert.AreEqual(Now.AddHours(3), (await a.GetAsync("proj-1"))!.Expires);
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public async Task Renew_RefusedWithinTheMarginBeforeExpiry()
    {
        var store = new InMemoryPoolLeaseStore();
        var clock = Now;
        var a = new PoolLeases(store, new PoolOwner("X", "1", "runA"), () => clock);
        Assert.IsTrue(await a.TryClaimAsync(1, "proj-1", "", ""));

        clock = Now.AddHours(2).AddMinutes(-10);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => a.RenewAsync("proj-1"));
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public async Task Release_DeletesOnlyOurOwnLease()
    {
        var store = new InMemoryPoolLeaseStore();
        var a = new PoolLeases(store, new PoolOwner("X", "1", "runA"), () => Now);
        var b = new PoolLeases(store, new PoolOwner("Y", "2", "runB"), () => Now);
        Assert.IsTrue(await a.TryClaimAsync(5, "proj-5", "", ""));

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => b.ReleaseAsync("proj-5"));
        await a.ReleaseAsync("proj-5");

        Assert.IsNull(await a.GetAsync("proj-5"));
        Assert.AreEqual(0, (await store.ReadAllAsync()).Count());
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Branch_IsAdmtsLeaseRef()
    {
        Assert.AreEqual("refs/heads/lease/07", GitRefPoolLeaseStore.BranchFor(7));
    }
}
