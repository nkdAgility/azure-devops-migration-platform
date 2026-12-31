// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions;
using DevOpsMigrationPlatform.Abstractions.Agent.WorkItems;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace DevOpsMigrationPlatform.Infrastructure.Tests.Import;

[TestClass]
public class PreventDuplicateWorkItemsTests
{
    // ── Helper ────────────────────────────────────────────────────────────────

    private static async Task RunProcessorAsync(PreventDuplicateWorkItemsContext ctx, int sourceId, string extraFields = "")
    {
        var folderPath = $"WorkItems/2024-01-01/00000638000000000001-{sourceId}-0";
        ctx.FolderPath = folderPath;

        var revisionJson = $$"""
        {
          "WorkItemId": {{sourceId}},
          "RevisionIndex": 0,
          "Fields": [{"ReferenceName": "System.WorkItemType", "Value": "Task"}{{extraFields}}],
          "Attachments": [],
          "RelatedLinks": [],
          "ExternalLinks": [],
          "Hyperlinks": [],
          "EmbeddedImages": []
        }
        """;

        ctx.MockArtefactStore
            .Setup(s => s.ReadAsync($"{folderPath}/revision.json", It.IsAny<CancellationToken>()))
            .ReturnsAsync(revisionJson);
        ctx.MockArtefactStore
            .Setup(s => s.ReadAsync($"{folderPath}/comment.json", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        ctx.MockIdMapStore
            .Setup(s => s.RecordSkippedRevisionAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<int, string, CancellationToken>((_, reason, _) =>
            {
                ctx.SkippedRevisionRecorded = true;
                ctx.SkippedReason = reason;
            })
            .Returns(Task.CompletedTask);

        // One source revision = one save on the target (#169): a new item is created from the whole
        // revision; CreateWorkItemAsync is not set up, so the strict mock fails if it is used.
        ctx.MockTarget
            .Setup(t => t.CreateFromRevisionAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<WorkItemField>>(),
                It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(),
                It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<PendingAttachment>>(), It.IsAny<CancellationToken>()))
            .Callback((string _, IReadOnlyList<WorkItemField> fields, IReadOnlyList<RelatedWorkItemLink> _, IReadOnlyList<ExternalWorkItemLink> _,
                IReadOnlyList<HyperlinkWorkItemLink> _, IReadOnlyList<PendingAttachment> _, CancellationToken _) =>
            {
                ctx.CreateWorkItemCalled = true;
                ctx.CreatedFields = fields;
            })
            .ReturnsAsync(new ImportedWorkItemResult { TargetWorkItemId = 999, IsNewlyCreated = true });

        ctx.MockIdMapStore
            .Setup(s => s.SetWorkItemMappingAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback<int, int, CancellationToken>((src, tgt, _) =>
            {
                ctx.RecordedMapping = (src, tgt);
                ctx.MockIdMapStore
                    .Setup(s => s.GetTargetWorkItemIdAsync(src, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(tgt);
            })
            .Returns(Task.CompletedTask);

        ctx.MockIdMapStore.Setup(s => s.GetAppliedLinkKeysAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<string>());
        ctx.MockIdMapStore.Setup(s => s.SetAppliedLinkKeysAsync(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        ctx.MockIdMapStore
            .Setup(s => s.GetLastRevisionIndexAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);
        ctx.MockIdMapStore
            .Setup(s => s.UpdateLastRevisionIndexAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        ctx.MockTarget
            .Setup(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Callback(() => ctx.ApplyRevisionCount++)
            .Returns(Task.CompletedTask);
        ctx.MockIdMapStore
            .Setup(s => s.GetAttachmentIdAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        ctx.SetupCommonMocks();

        await ctx.BuildProcessor().ImportRevisionAsync(
            folderPath, null,
            ctx.MockResolutionStrategy.Object, CancellationToken.None);
    }

    // ── Tests ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// #169 live E2E: one source revision is one save on the target. The first revision of a new
    /// item is created in one call carrying the whole prepared revision (paths included); there is
    /// no second save of the same revision (VS402625 "Dates must be increasing").
    /// </summary>
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_NewItem_IsCreatedFromTheWholeRevisionInOneSave()
    {
        var ctx = new PreventDuplicateWorkItemsContext();
        ctx.MockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(43, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);

        await RunProcessorAsync(ctx, sourceId: 43, extraFields:
            """, {"ReferenceName": "System.AreaPath", "Value": "SourceProject\\Team A"}, {"ReferenceName": "System.IterationPath", "Value": "SourceProject\\Sprint 1"}, {"ReferenceName": "System.Title", "Value": "E2E169"}""");

        Assert.IsTrue(ctx.CreateWorkItemCalled);
        var names = ctx.CreatedFields!.Select(f => f.ReferenceName).ToArray();
        CollectionAssert.Contains(names, "System.AreaPath");
        CollectionAssert.Contains(names, "System.IterationPath");
        CollectionAssert.Contains(names, "System.Title");
        Assert.AreEqual(0, ctx.ApplyRevisionCount, "The creating revision must not be saved a second time.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_MappedItem_IsSavedOnceWithTheRevision()
    {
        var ctx = new PreventDuplicateWorkItemsContext();
        ctx.MockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(44, It.IsAny<CancellationToken>()))
            .ReturnsAsync(500);
        ctx.MockTarget
            .Setup(t => t.WorkItemExistsAsync(500, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await RunProcessorAsync(ctx, sourceId: 44);

        Assert.IsFalse(ctx.CreateWorkItemCalled);
        Assert.AreEqual(1, ctx.ApplyRevisionCount);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_RecordsSkipAndAdvancesCursor_WhenMappedTargetWorkItemDeleted()
    {
        // Arrange — source 42 mapped to target 100; target 100 does not exist
        var ctx = new PreventDuplicateWorkItemsContext();
        ctx.MockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(100);
        ctx.MockTarget
            .Setup(t => t.WorkItemExistsAsync(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await RunProcessorAsync(ctx, sourceId: 42);

        // Assert — skipped with reason TargetWorkItemDeleted
        Assert.IsTrue(ctx.SkippedRevisionRecorded, "Expected RecordSkippedRevisionAsync to be called.");
        Assert.AreEqual("TargetWorkItemDeleted", ctx.SkippedReason);

        // Assert — cursor advanced to Completed
        Assert.IsTrue(
            ctx.WrittenCursors.Any(c => c.Stage == CursorStage.Completed),
            "Expected cursor to be advanced to Completed.");

        // Assert — no duplicate creation
        Assert.IsFalse(ctx.CreateWorkItemCalled, "CreateWorkItemAsync should NOT have been called.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_CreatesNewWorkItemAndRecordsMapping_WhenNoMappingExists()
    {
        // Arrange — source 43 has no mapping
        var ctx = new PreventDuplicateWorkItemsContext();
        ctx.MockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(43, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);

        // Act
        await RunProcessorAsync(ctx, sourceId: 43);

        // Assert — new work item created
        Assert.IsTrue(ctx.CreateWorkItemCalled, "Expected CreateWorkItemAsync to be called.");

        // Assert — mapping recorded
        Assert.IsNotNull(ctx.RecordedMapping, "Expected SetWorkItemMappingAsync to be called.");
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_SkipsCreation_WhenValidMappingExists()
    {
        // Arrange — source 44 mapped to target 200; target 200 exists
        var ctx = new PreventDuplicateWorkItemsContext();
        ctx.MockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(44, It.IsAny<CancellationToken>()))
            .ReturnsAsync(200);
        ctx.MockTarget
            .Setup(t => t.WorkItemExistsAsync(200, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await RunProcessorAsync(ctx, sourceId: 44);

        // Assert — no new creation
        Assert.IsFalse(ctx.CreateWorkItemCalled, "CreateWorkItemAsync should NOT have been called.");

        // Assert — existing mapping not overwritten
        ctx.MockIdMapStore.Verify(
            s => s.SetWorkItemMappingAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}


