// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions;
using DevOpsMigrationPlatform.Infrastructure.Agent.WorkItems;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.Infrastructure.Tests.Import;

[TestClass]
[TestCategory("CodeTest")]
[TestCategory("IntegrationTests")]
public class SqliteIdMapStoreTests
{
    private string _tempDbPath = string.Empty;

    [TestInitialize]
    public void Setup()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".db");
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        if (File.Exists(_tempDbPath))
        {
            // Ensure connection is closed before deleting
            await Task.Delay(50);
            try { File.Delete(_tempDbPath); } catch { }
        }
    }

    private SqliteIdMapStore CreateAndInitialise()
    {
        var store = new SqliteIdMapStore(_tempDbPath);
        return store;
    }

    // ── InitializeAsync_CreatesTablesIfNotExists ──────────────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task InitializeAsync_CreatesTablesIfNotExists()
    {
        await using var store = CreateAndInitialise();
        await store.InitializeAsync(CancellationToken.None);

        // Re-opening the same file should not throw
        await using var store2 = new SqliteIdMapStore(_tempDbPath);
        await store2.InitializeAsync(CancellationToken.None);
    }

    // ── AppliedLinkKeys_RoundTrip_ReplacesThePreviousSet ──────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task AppliedLinkKeys_RoundTrip_ReplacesThePreviousSet()
    {
        // #232: the links the import applied are kept per source item and survive a reopen.
        await using (var store = CreateAndInitialise())
        {
            await store.InitializeAsync(CancellationToken.None);
            Assert.AreEqual(0, (await store.GetAppliedLinkKeysAsync(5, CancellationToken.None)).Count);
            await store.SetAppliedLinkKeysAsync(5, new[] { "R|System.LinkTypes.Related|202", "H|https://a.example" }, CancellationToken.None);
            await store.SetAppliedLinkKeysAsync(5, new[] { "H|https://a.example" }, CancellationToken.None);
        }

        await using var reopened = new SqliteIdMapStore(_tempDbPath);
        await reopened.InitializeAsync(CancellationToken.None);
        CollectionAssert.AreEquivalent(new[] { "H|https://a.example" }, System.Linq.Enumerable.ToArray(await reopened.GetAppliedLinkKeysAsync(5, CancellationToken.None)));
    }

    // ── AppliedLinkKeys_LinkBetweenItems_IsRecordedOnBothEnds ─────────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task AppliedLinkKeys_LinkBetweenItems_IsRecordedOnBothEnds()
    {
        // #232: a link has two ends, so either item's next revision can remove it.
        await using var store = CreateAndInitialise();
        await store.InitializeAsync(CancellationToken.None);
        await store.SetWorkItemMappingAsync(1, 101, CancellationToken.None);
        await store.SetWorkItemMappingAsync(2, 102, CancellationToken.None);
        await store.SetAppliedLinkKeysAsync(2, new[] { "H|https://a.example" }, CancellationToken.None);

        await store.SetAppliedLinkKeysAsync(1, new[] { "R|System.LinkTypes.Hierarchy-Forward|102", "R|System.LinkTypes.Related|102" }, CancellationToken.None);
        CollectionAssert.AreEquivalent(
            new[] { "H|https://a.example", "R|System.LinkTypes.Hierarchy-Reverse|101", "R|System.LinkTypes.Related|101" },
            System.Linq.Enumerable.ToArray(await store.GetAppliedLinkKeysAsync(2, CancellationToken.None)));

        await store.SetAppliedLinkKeysAsync(1, new[] { "R|System.LinkTypes.Related|102" }, CancellationToken.None);
        CollectionAssert.AreEquivalent(
            new[] { "H|https://a.example", "R|System.LinkTypes.Related|101" },
            System.Linq.Enumerable.ToArray(await store.GetAppliedLinkKeysAsync(2, CancellationToken.None)),
            "Dropping the link at one end drops it at the other.");
    }

    // ── GetTargetWorkItemIdAsync_WhenNotMapped_ReturnsNull ────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task GetTargetWorkItemIdAsync_WhenNotMapped_ReturnsNull()
    {
        await using var store = CreateAndInitialise();
        await store.InitializeAsync(CancellationToken.None);

        var result = await store.GetTargetWorkItemIdAsync(42, CancellationToken.None);

        Assert.IsNull(result);
    }

    // ── SetWorkItemMappingAsync_ThenGet_ReturnsTargetId ───────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task SetWorkItemMappingAsync_ThenGet_ReturnsTargetId()
    {
        await using var store = CreateAndInitialise();
        await store.InitializeAsync(CancellationToken.None);

        await store.SetWorkItemMappingAsync(sourceId: 10, targetId: 999, CancellationToken.None);
        var result = await store.GetTargetWorkItemIdAsync(10, CancellationToken.None);

        Assert.AreEqual(999, result);
    }

    // ── SetWorkItemMappingAsync_WhenCalledTwice_UpdatesExisting ───────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task SetWorkItemMappingAsync_WhenCalledTwice_UpdatesExistingEntry()
    {
        await using var store = CreateAndInitialise();
        await store.InitializeAsync(CancellationToken.None);

        await store.SetWorkItemMappingAsync(1, 100, CancellationToken.None);
        await store.SetWorkItemMappingAsync(1, 200, CancellationToken.None); // should replace

        var result = await store.GetTargetWorkItemIdAsync(1, CancellationToken.None);
        Assert.AreEqual(200, result);
    }

    // ── GetAttachmentIdAsync_WhenNotMapped_ReturnsNull ────────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task GetAttachmentIdAsync_WhenNotMapped_ReturnsNull()
    {
        await using var store = CreateAndInitialise();
        await store.InitializeAsync(CancellationToken.None);

        var result = await store.GetAttachmentIdAsync(1, 0, "file.png", CancellationToken.None);

        Assert.IsNull(result);
    }

    // ── SetAttachmentMappingAsync_ThenGet_ReturnsAttachmentId ─────────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task SetAttachmentMappingAsync_ThenGet_ReturnsAttachmentId()
    {
        await using var store = CreateAndInitialise();
        await store.InitializeAsync(CancellationToken.None);

        await store.SetAttachmentMappingAsync(1, 0, "file.png", "https://target/att/1", CancellationToken.None);
        var result = await store.GetAttachmentIdAsync(1, 0, "file.png", CancellationToken.None);

        Assert.AreEqual("https://target/att/1", result);
    }

    // ── SeedWorkItemMappingsAsync_SeededEntriesAreQueryable ───────────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task SeedWorkItemMappingsAsync_SeededEntriesAreQueryable()
    {
        await using var store = CreateAndInitialise();
        await store.InitializeAsync(CancellationToken.None);

        var entries = new[]
        {
            new IdMapEntry { SourceId = 10, TargetId = 100 },
            new IdMapEntry { SourceId = 20, TargetId = 200 },
        };
        await store.SeedWorkItemMappingsAsync(entries.ToAsyncEnumerable(CancellationToken.None), CancellationToken.None);

        var result10 = await store.GetTargetWorkItemIdAsync(10, CancellationToken.None);
        var result20 = await store.GetTargetWorkItemIdAsync(20, CancellationToken.None);

        Assert.AreEqual(100, result10);
        Assert.AreEqual(200, result20);
    }

    // ── SeedWorkItemMappingsAsync_DoesNotOverwriteExistingEntry ──────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task SeedWorkItemMappingsAsync_DoesNotOverwriteExistingEntry()
    {
        await using var store = CreateAndInitialise();
        await store.InitializeAsync(CancellationToken.None);

        // Pre-existing mapping
        await store.SetWorkItemMappingAsync(5, 50, CancellationToken.None);

        // Seed tries to set 5→999 — should be ignored (INSERT OR IGNORE)
        var seedEntry = new[] { new IdMapEntry { SourceId = 5, TargetId = 999 } };
        await store.SeedWorkItemMappingsAsync(seedEntry.ToAsyncEnumerable(CancellationToken.None), CancellationToken.None);

        var result = await store.GetTargetWorkItemIdAsync(5, CancellationToken.None);
        Assert.AreEqual(50, result, "Existing mapping should not be overwritten by seed.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task SeedWorkItemMappingsAsync_WhenDuplicateCandidatesExist_UsesDeterministicFirstMapping()
    {
        foreach (var connectorType in new[] { "AzureDevOpsServices", "TeamFoundationServer", "Simulated" })
        {
            await using var store = CreateAndInitialise();
            await store.InitializeAsync(CancellationToken.None);

            var entries = new[]
            {
                new IdMapEntry { SourceId = 42, TargetId = 420 },
                new IdMapEntry { SourceId = 42, TargetId = 421 }
            };

            await store.SeedWorkItemMappingsAsync(entries.ToAsyncEnumerable(CancellationToken.None), CancellationToken.None);

            var mapped = await store.GetTargetWorkItemIdAsync(42, CancellationToken.None);
            Assert.AreEqual(420, mapped, $"{connectorType} tie-break must be deterministic and preserve first-seen mapping.");
        }
    }

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task SeedWorkItemMappingsAsync_WhenCacheRebuildRunsAgain_PreservesResumeEquivalentMappings()
    {
        foreach (var connectorType in new[] { "AzureDevOpsServices", "TeamFoundationServer", "Simulated" })
        {
            await using (var firstRunStore = CreateAndInitialise())
            {
                await firstRunStore.InitializeAsync(CancellationToken.None);
                await firstRunStore.SetWorkItemMappingAsync(7, 700, CancellationToken.None);

                var firstRunSeed = new[]
                {
                    new IdMapEntry { SourceId = 7, TargetId = 701 },
                    new IdMapEntry { SourceId = 8, TargetId = 800 }
                };
                await firstRunStore.SeedWorkItemMappingsAsync(firstRunSeed.ToAsyncEnumerable(CancellationToken.None), CancellationToken.None);
            }

            await using var resumedStore = new SqliteIdMapStore(_tempDbPath);
            await resumedStore.InitializeAsync(CancellationToken.None);

            var rebuildSeed = new[]
            {
                new IdMapEntry { SourceId = 7, TargetId = 702 },
                new IdMapEntry { SourceId = 8, TargetId = 801 }
            };
            await resumedStore.SeedWorkItemMappingsAsync(rebuildSeed.ToAsyncEnumerable(CancellationToken.None), CancellationToken.None);

            var source7 = await resumedStore.GetTargetWorkItemIdAsync(7, CancellationToken.None);
            var source8 = await resumedStore.GetTargetWorkItemIdAsync(8, CancellationToken.None);

            Assert.AreEqual(700, source7, $"{connectorType} rebuild/resume must preserve pre-existing source mapping.");
            Assert.AreEqual(800, source8, $"{connectorType} rebuild/resume must preserve first-seeded mapping from prior run.");
        }
    }

    // ── Long package paths (Windows MAX_PATH) ─────────────────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    [DataRow(240)]
    [DataRow(250)]
    [DataRow(255)]
    [DataRow(259)]
    [DataRow(260)]
    [DataRow(320)]
    public async Task SetWorkItemMappingAsync_AtLongDatabasePath_PersistsMapping(int dbPathLength)
    {
        var root = Path.Combine(Path.GetTempPath(), "idmap-longpath-" + Path.GetRandomFileName());
        var dbPath = BuildDatabasePathOfLength(root, dbPathLength);
        try
        {
            await using (var store = new SqliteIdMapStore(dbPath))
            {
                await store.InitializeAsync(CancellationToken.None);
                await store.SetWorkItemMappingAsync(sourceId: 10, targetId: 999, CancellationToken.None);
            }

            await using var reopened = new SqliteIdMapStore(dbPath);
            await reopened.InitializeAsync(CancellationToken.None);
            var result = await reopened.GetTargetWorkItemIdAsync(10, CancellationToken.None);

            Assert.AreEqual(999, result, $"Mapping must persist for a {dbPath.Length}-character database path.");
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            // The \\?\ form (needed past MAX_PATH) is Windows-only.
            var deletePath = OperatingSystem.IsWindows() ? @"\\?\" + root : root;
            try { Directory.Delete(deletePath, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>Builds <c>root\aaa…\idmap.db</c> whose full path is exactly <paramref name="length"/> characters.</summary>
    private static string BuildDatabasePathOfLength(string root, int length)
    {
        const string fileName = "idmap.db";
        var remaining = length - root.Length - fileName.Length - 1;
        if (remaining < 2)
            Assert.Fail($"Temp root '{root}' is too long to build a {length}-character path.");

        var path = root;
        while (remaining > 0)
        {
            // Each segment costs its name plus one separator; keep segments well under 255.
            var segment = Math.Min(remaining - 1, 100);
            if (remaining - 1 - segment == 1) segment--; // avoid leaving a 1-char remainder (no room for name + separator)
            path = Path.Combine(path, new string('d', segment));
            remaining -= segment + 1;
        }

        var full = Path.Combine(path, fileName);
        Assert.AreEqual(length, full.Length, "Test path builder produced the wrong length.");
        return full;
    }
}

/// <summary>
/// Extension to convert arrays to IAsyncEnumerable for test setup.
/// </summary>
internal static class TestAsyncEnumerableExtensions
{
    public static async IAsyncEnumerable<T> ToAsyncEnumerable<T>(
        this IEnumerable<T> source,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        foreach (var item in source)
        {
            ct.ThrowIfCancellationRequested();
            yield return item;
            await Task.Yield();
        }
    }
}
