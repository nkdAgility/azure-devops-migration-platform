// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions;
using DevOpsMigrationPlatform.Abstractions.Agent.Tools;
using DevOpsMigrationPlatform.Abstractions.Agent.WorkItems;
using DevOpsMigrationPlatform.Abstractions.Options;
using DevOpsMigrationPlatform.Abstractions.Storage;
using DevOpsMigrationPlatform.Infrastructure.Agent.WorkItems;
using DevOpsMigrationPlatform.Infrastructure.Agent.WorkItems.Extensions;
using DevOpsMigrationPlatform.Infrastructure.Agent.WorkItems.Revisions;
using DevOpsMigrationPlatform.Infrastructure.Agent.Tests.TestUtilities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace DevOpsMigrationPlatform.Infrastructure.Tests.Import;

[TestClass]
public class WorkItemResolutionProcessorTests
{
    private static readonly string _minimalRevisionJson =
        """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";

    private const string Folder = "WorkItems/2024-01-01/00000638000000000001-1-0";

    private Mock<ICheckpointingService> _mockCheckpointing = null!;
    private Mock<IWorkItemTarget> _mockTarget = null!;
    private Mock<IIdMapStore> _mockIdMapStore = null!;
    private Mock<IIdentityTranslationTool> _mockIdentityMapping = null!;
    private Mock<IWorkItemResolutionStrategy> _mockResolutionStrategy = null!;
    private Mock<IPackageAccess> _mockPackage = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockCheckpointing = new Mock<ICheckpointingService>(MockBehavior.Strict);
        _mockTarget = new Mock<IWorkItemTarget>(MockBehavior.Strict);
        _mockIdMapStore = new Mock<IIdMapStore>(MockBehavior.Strict);
        _mockIdentityMapping = new Mock<IIdentityTranslationTool>(MockBehavior.Loose);
        _mockResolutionStrategy = new Mock<IWorkItemResolutionStrategy>(MockBehavior.Strict);
        _mockPackage = PackageTestFactory.CreateLooseMock();

        // Default identity pass-through
        _mockIdentityMapping
            .Setup(s => s.IsEnabled)
            .Returns(true);
        _mockIdentityMapping
            .Setup(s => s.Translate(It.IsAny<string>(), It.IsAny<IdentityTranslationMap>()))
            .Returns<string, IdentityTranslationMap>((id, _) => id);
    }

    private WorkItemResolutionProcessor CreateSut(
        IReadOnlyList<WorkItemRevisionStage>? extensionStages = null,
        DevOpsMigrationPlatform.Abstractions.Options.EmbeddedImagesExtensionOptionsConfig? embeddedImagesOptions = null)
        => new WorkItemResolutionProcessor(
            _mockTarget.Object,
            _mockIdMapStore.Object,
            _mockCheckpointing.Object,
            _mockIdentityMapping.Object,
            NullLogger<WorkItemResolutionProcessor>.Instance,
            "https://dev.azure.com/contoso",
            "Shop",
            moduleExtensions: new[] { new CommentsWorkItemExtension(Options.Create(new CommentsExtensionOptions()),
            DevOpsMigrationPlatform.Infrastructure.Agent.Tests.TestUtilities.TestConnectorCapabilities.All) },
            package: _mockPackage.Object,
            extensionStages: extensionStages,
            embeddedImagesOptions: embeddedImagesOptions);

    // ── ProcessAsync_WhenRevisionJsonMissing_SkipsFolder ──────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenRevisionJsonMissing_SkipsFolder()
    {
        SetupPackageText($"{Folder}/revision.json", null);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        // No target calls should be made
        _mockTarget.VerifyNoOtherCalls();
        _mockIdMapStore.VerifyNoOtherCalls();
    }

    // ── ProcessAsync_WhenWorkItemNotMapped_CreatesNewWorkItem ─────────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenWorkItemNotMapped_CreatesNewWorkItem()
    {
        SetupRevisionJson();
        // Use SetupSequence: first Stage A check returns null (not mapped), second
        // resolve call (after creation) returns 99. Avoids Moq LIFO override from
        // SetupTargetFieldsAndLinks overwriting the Any→null setup.
        _mockIdMapStore
            .SetupSequence(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null)
            .ReturnsAsync(99);
        _mockIdMapStore
            .Setup(s => s.SetWorkItemMappingAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _mockIdMapStore
            .Setup(s => s.GetAttachmentIdAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        SetupTargetCreate(newTargetId: 99);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(99, It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        // #169: one source revision = one save — an unmapped item is created once, from the whole revision.
        _mockTarget.Verify(t => t.CreateFromRevisionAsync("Task", It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<PendingAttachment>>(), It.IsAny<CancellationToken>()), Times.Once);
        // PR #222 review: and the created item is not then saved again from the same revision.
        _mockTarget.Verify(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── ProcessAsync_WhenCreatingWithAttachments_PersistsAttachmentMappings ───

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenCreatingWithAttachments_PersistsAttachmentMappings()
    {
        // PR #222 review: if the run stops after the create but before the cursor moves, the
        // resume takes the existing-item path; the attachment mappings must already be saved so
        // it reuses the uploaded attachments instead of uploading them again.
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[{"RelativePath":"attachments/a.txt","OriginalName":"a.txt"}],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        SetupRevisionJson(json);
        SetupPackageBinary($"{Folder}/attachments/a.txt", new byte[] { 1, 2, 3 });
        SetupNoMapping();
        _mockIdMapStore
            .SetupSequence(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null)
            .ReturnsAsync(99);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        _mockIdMapStore
            .Setup(s => s.SetAttachmentMappingAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        IReadOnlyList<PendingAttachment>? passed = null;
        _mockTarget
            .Setup(t => t.CreateFromRevisionAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<PendingAttachment>>(), It.IsAny<CancellationToken>()))
            .Callback<string, IReadOnlyList<WorkItemField>, IReadOnlyList<RelatedWorkItemLink>, IReadOnlyList<ExternalWorkItemLink>, IReadOnlyList<HyperlinkWorkItemLink>, IReadOnlyList<PendingAttachment>, CancellationToken>((_, _, _, _, _, attachments, _) => passed = attachments)
            .ReturnsAsync(() => new ImportedWorkItemResult
            {
                TargetWorkItemId = 99,
                IsNewlyCreated = true,
                CreatedAttachments = [new CreatedAttachment(passed![0].RelativePath!, "https://target/_apis/wit/attachments/a")]
            });

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        Assert.AreEqual("attachments/a.txt", passed!.Single().RelativePath);
        _mockIdMapStore.Verify(s => s.SetAttachmentMappingAsync(1, 0, "attachments/a.txt", "https://target/_apis/wit/attachments/a", It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── ProcessAsync_WhenStrategyFindsTheTarget_PersistsTheMapping ────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenStrategyFindsTheTarget_PersistsTheMapping()
    {
        // PR #222 review: the live fallback (e.g. a provenance field on the target) found item 55
        // for source 1; without saving that mapping the later lookup fails and the next revision
        // would not find it either.
        SetupRevisionJson();
        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        _mockIdMapStore.Setup(s => s.SetWorkItemMappingAsync(1, 55, It.IsAny<CancellationToken>()))
            .Callback(() => _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(55))
            .Returns(Task.CompletedTask);
        _mockIdMapStore.Setup(s => s.GetAttachmentIdAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        _mockResolutionStrategy.Setup(s => s.ResolveSingleAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(55);
        _mockResolutionStrategy.Setup(s => s.ProvenanceFor(It.IsAny<int>())).Returns(ImportProvenance.Empty);
        SetupCursorWrites();
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(55, It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockIdMapStore.Verify(s => s.SetWorkItemMappingAsync(1, 55, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── ProcessAsync_LinkedPair_LinkIsMadeWhenTheSecondItemArrives ────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_LinkedPair_LinkIsMadeWhenTheSecondItemArrives()
    {
        // PR #222 review: source items 1 and 2 are linked; each side's revision carries the link.
        // Item 1 is imported first, so its link to 2 waits; item 2 then arrives with the reverse
        // link to 1, which is mapped, so the target link is made from item 2's side.
        const string folder2 = "WorkItems/2024-01-01/00000638000000000002-2-0";
        SetupRevisionJson("""{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[],"RelatedLinks":[{"ArtifactLinkType":"System.LinkTypes.Related","RelatedWorkItemId":2}],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""");
        SetupPackageText($"{folder2}/revision.json", """{"WorkItemId":2,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[],"RelatedLinks":[{"ArtifactLinkType":"System.LinkTypes.Related","RelatedWorkItemId":1}],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""");
        SetupPackageText($"{folder2}/comment.json", null);

        var map = new Dictionary<int, int>();
        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => map.TryGetValue(id, out var t) ? t : (int?)null);
        _mockIdMapStore.Setup(s => s.SetWorkItemMappingAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback<int, int, CancellationToken>((s, t, _) => map[s] = t).Returns(Task.CompletedTask);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        var created = new List<(int Target, IReadOnlyList<RelatedWorkItemLink> Links)>();
        var nextId = 100;
        _mockTarget
            .Setup(t => t.CreateFromRevisionAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<PendingAttachment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, IReadOnlyList<WorkItemField> _, IReadOnlyList<RelatedWorkItemLink> links, IReadOnlyList<ExternalWorkItemLink> _, IReadOnlyList<HyperlinkWorkItemLink> _, IReadOnlyList<PendingAttachment> _, CancellationToken _) =>
            {
                var id = ++nextId;
                created.Add((id, links));
                return new ImportedWorkItemResult { TargetWorkItemId = id, IsNewlyCreated = true };
            });

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);
        await sut.ImportRevisionAsync(folder2, null, _mockResolutionStrategy.Object, CancellationToken.None);

        Assert.AreEqual(0, created[0].Links.Count, "Item 1's link waits: item 2 is not on the target yet.");
        Assert.AreEqual(map[1], created[1].Links.Single().RelatedWorkItemId, "Item 2 links to item 1's target ID.");
    }

    // ── ProcessAsync_RelatedLinks_AreRemappedToTargetIds ──────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_RelatedLinks_AreRemappedToTargetIds()
    {
        // PR #222 review: a link to source item 2 must point at its target item (202), never at
        // target item 2. A link to an item not yet imported is left for that item's own revision,
        // which carries the reverse link.
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[],"RelatedLinks":[{"ArtifactLinkType":"System.LinkTypes.Related","RelatedWorkItemId":2},{"ArtifactLinkType":"System.LinkTypes.Related","RelatedWorkItemId":3}],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        SetupRevisionJson(json);
        SetupNoMapping();
        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(77);
        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(202);
        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        _mockTarget.Setup(t => t.WorkItemExistsAsync(77, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        IReadOnlyList<RelatedWorkItemLink>? passed = null;
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(77, It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyList<WorkItemField>, IReadOnlyList<RelatedWorkItemLink>, IReadOnlyList<ExternalWorkItemLink>, IReadOnlyList<HyperlinkWorkItemLink>, IReadOnlyList<AttachmentUploadResult>, WorkItemRelations, CancellationToken>((_, _, links, _, _, _, _, _) => passed = links)
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        Assert.AreEqual(202, passed!.Single().RelatedWorkItemId);
    }

    // ── ProcessAsync_ExistingItem_RemovesLinksThatLeftTheSnapshot ─────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_ExistingItem_RemovesLinksThatLeftTheSnapshot()
    {
        // #232, R-AGT-029: links the import added that are not in this revision are removed;
        // links still in the snapshot stay, and the new snapshot is recorded for the next revision.
        var json = """{"WorkItemId":1,"RevisionIndex":1,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[],"RelatedLinks":[{"ArtifactLinkType":"System.LinkTypes.Related","RelatedWorkItemId":2}],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        SetupRevisionJson(json);
        SetupNoMapping();
        SetupCursorWrites();
        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(77);
        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(202);
        _mockIdMapStore.Setup(s => s.GetAppliedLinkKeysAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "R|System.LinkTypes.Related|202", "H|https://gone.example" });
        IReadOnlyCollection<string>? recorded = null;
        _mockIdMapStore.Setup(s => s.SetAppliedLinkKeysAsync(1, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyCollection<string>, CancellationToken>((_, keys, _) => recorded = keys)
            .Returns(Task.CompletedTask);
        _mockTarget.Setup(t => t.WorkItemExistsAsync(77, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        SetupResolutionStrategyNoOp();
        WorkItemRelations? removed = null;
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(77, It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyList<WorkItemField>, IReadOnlyList<RelatedWorkItemLink>, IReadOnlyList<ExternalWorkItemLink>, IReadOnlyList<HyperlinkWorkItemLink>, IReadOnlyList<AttachmentUploadResult>, WorkItemRelations, CancellationToken>((_, _, _, _, _, _, r, _) => removed = r)
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        Assert.AreEqual("https://gone.example", removed!.Hyperlinks.Single().Location);
        Assert.AreEqual(0, removed.RelatedLinks.Count, "The related link is still in the snapshot.");
        CollectionAssert.AreEquivalent(new[] { "R|System.LinkTypes.Related|202" }, recorded!.ToArray());
    }

    // ── ProcessAsync_ChildLink_WaitsWhileTheChildStillHasAnotherParent ────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    [DataRow("R|System.LinkTypes.Hierarchy-Reverse|55", 0, DisplayName = "Another parent is recorded: the child's own revision moves it")]
    [DataRow("R|System.LinkTypes.Hierarchy-Reverse|77", 1, DisplayName = "This item is the recorded parent: the link stays")]
    [DataRow("R|System.LinkTypes.Related|55", 1, DisplayName = "No parent is recorded: this item adds the link")]
    public async Task ProcessAsync_ChildLink_WaitsWhileTheChildStillHasAnotherParent(string childKey, int expectedLinks)
    {
        // #232: Azure DevOps lists a moved child on its new parent's last revision, even when that revision is older
        // than the move. Adding it then gives the child two parents, which Azure DevOps refuses (TF201036).
        var json = """{"WorkItemId":1,"RevisionIndex":1,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"User Story"}],"Attachments":[],"RelatedLinks":[{"ArtifactLinkType":"System.LinkTypes.Hierarchy-Forward","RelatedWorkItemId":2}],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        SetupRevisionJson(json);
        SetupNoMapping();
        SetupCursorWrites();
        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(77);
        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(202);
        _mockIdMapStore.Setup(s => s.GetAppliedLinkKeysAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { childKey });
        IReadOnlyCollection<string>? recorded = null;
        _mockIdMapStore.Setup(s => s.SetAppliedLinkKeysAsync(1, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyCollection<string>, CancellationToken>((_, keys, _) => recorded = keys)
            .Returns(Task.CompletedTask);
        _mockTarget.Setup(t => t.WorkItemExistsAsync(77, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        SetupResolutionStrategyNoOp();
        IReadOnlyList<RelatedWorkItemLink>? added = null;
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(77, It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyList<WorkItemField>, IReadOnlyList<RelatedWorkItemLink>, IReadOnlyList<ExternalWorkItemLink>, IReadOnlyList<HyperlinkWorkItemLink>, IReadOnlyList<AttachmentUploadResult>, WorkItemRelations, CancellationToken>((_, _, links, _, _, _, _, _) => added = links)
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        Assert.AreEqual(expectedLinks, added!.Count);
        Assert.AreEqual(expectedLinks, recorded!.Count, "A link that waits is not recorded as applied.");
    }

    // ── ImportRevisions_SimulatedTarget_EndsWithTheLinksOfTheLastRevision ─────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task ImportRevisions_SimulatedTarget_EndsWithTheLinksOfTheLastRevision()
    {
        // #232 end to end: the real processor, ID map and Simulated target. Item 3 drops its Related link to item 1
        // and moves from parent 1 to parent 2, whose earlier revision already lists it as a child.
        static string Revision(int id, int index, params (string Type, int Id)[] links) =>
            $$"""{"WorkItemId":{{id}},"RevisionIndex":{{index}},"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[],"RelatedLinks":[{{string.Join(",", links.Select(l => $$"""{"ArtifactLinkType":"System.LinkTypes.{{l.Type}}","RelatedWorkItemId":{{l.Id}}}"""))}}],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        var revisions = new[]
        {
            ("WorkItems/2024-01-01/00000638000000000001-1-0", Revision(1, 0)),
            ("WorkItems/2024-01-01/00000638000000000002-2-0", Revision(2, 0)),
            ("WorkItems/2024-01-01/00000638000000000003-3-0", Revision(3, 0, ("Hierarchy-Reverse", 1), ("Related", 1))),
            ("WorkItems/2024-01-01/00000638000000000004-2-1", Revision(2, 1, ("Hierarchy-Forward", 3))),
            ("WorkItems/2024-01-01/00000638000000000005-3-1", Revision(3, 1, ("Hierarchy-Reverse", 2))),
        };
        SetupCursorWrites();
        _mockResolutionStrategy.Setup(s => s.ResolveSingleAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        _mockResolutionStrategy.Setup(s => s.ProvenanceFor(It.IsAny<int>())).Returns(new ImportProvenance(Array.Empty<WorkItemField>(), Array.Empty<HyperlinkWorkItemLink>()));

        var dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"idmap-232-{Guid.NewGuid():N}.db");
        try
        {
            await using var store = new DevOpsMigrationPlatform.Infrastructure.Agent.WorkItems.Identity.SqliteIdMapStore(dbPath);
            await store.InitializeAsync(CancellationToken.None);
            var target = new DevOpsMigrationPlatform.Infrastructure.Simulated.Import.SimulatedWorkItemTarget();
            var sut = new WorkItemResolutionProcessor(
                target, store, _mockCheckpointing.Object, _mockIdentityMapping.Object,
                NullLogger<WorkItemResolutionProcessor>.Instance, "https://dev.azure.com/contoso", "Shop",
                moduleExtensions: new[] { new CommentsWorkItemExtension(Options.Create(new CommentsExtensionOptions()), TestConnectorCapabilities.All) }, package: _mockPackage.Object, extensionStages: Array.Empty<WorkItemRevisionStage>());

            foreach (var (folder, json) in revisions)
            {
                SetupPackageText($"{folder}/revision.json", json);
                await sut.ImportRevisionAsync(folder, null, _mockResolutionStrategy.Object, CancellationToken.None);
            }

            var secondParent = await store.GetTargetWorkItemIdAsync(2, CancellationToken.None);
            var child = await store.GetTargetWorkItemIdAsync(3, CancellationToken.None);
            var childLink = (await target.GetExistingRelationsAsync(child!.Value, CancellationToken.None)).RelatedLinks.Single();
            Assert.AreEqual("System.LinkTypes.Hierarchy-Reverse", childLink.ArtifactLinkType);
            Assert.AreEqual(secondParent, childLink.RelatedWorkItemId);
            Assert.AreEqual(0, (await target.GetExistingRelationsAsync(secondParent!.Value, CancellationToken.None)).RelatedLinks.Count,
                "The parent does not claim the child while it still has its first parent.");
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            System.IO.File.Delete(dbPath);
        }
    }

    // ── ImportRevisions_ParentAddedTheChild_ChildMoveRemovesTheOldParent ──────

    [TestCategory("CodeTest")]
    [TestCategory("IntegrationTests")]
    [TestMethod]
    public async Task ImportRevisions_ParentAddedTheChild_ChildMoveRemovesTheOldParent()
    {
        // #232: item 3 is imported before its first parent, so parent 1's revision adds the link. When item 3 then
        // moves to parent 2, its own save must still remove parent 1, or Azure DevOps refuses the second parent.
        static string Revision(int id, int index, string links) =>
            $$"""{"WorkItemId":{{id}},"RevisionIndex":{{index}},"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[],"RelatedLinks":[{{links}}],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        var revisions = new[]
        {
            ("WorkItems/2024-01-01/00000638000000000001-3-0", Revision(3, 0, "")),
            ("WorkItems/2024-01-01/00000638000000000002-1-0", Revision(1, 0, """{"ArtifactLinkType":"System.LinkTypes.Hierarchy-Forward","RelatedWorkItemId":3}""")),
            ("WorkItems/2024-01-01/00000638000000000003-2-0", Revision(2, 0, "")),
            ("WorkItems/2024-01-01/00000638000000000004-3-1", Revision(3, 1, """{"ArtifactLinkType":"System.LinkTypes.Hierarchy-Reverse","RelatedWorkItemId":2}""")),
        };
        SetupCursorWrites();
        _mockResolutionStrategy.Setup(s => s.ResolveSingleAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        _mockResolutionStrategy.Setup(s => s.ProvenanceFor(It.IsAny<int>())).Returns(new ImportProvenance(Array.Empty<WorkItemField>(), Array.Empty<HyperlinkWorkItemLink>()));
        var nextTargetId = 100;
        _mockTarget.Setup(t => t.CreateFromRevisionAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<PendingAttachment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ImportedWorkItemResult { TargetWorkItemId = ++nextTargetId });
        _mockTarget.Setup(t => t.WorkItemExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        WorkItemRelations? removed = null;
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(101, It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyList<WorkItemField>, IReadOnlyList<RelatedWorkItemLink>, IReadOnlyList<ExternalWorkItemLink>, IReadOnlyList<HyperlinkWorkItemLink>, IReadOnlyList<AttachmentUploadResult>, WorkItemRelations, CancellationToken>((_, _, _, _, _, _, links, _) => removed = links)
            .Returns(Task.CompletedTask);

        var dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"idmap-232-{Guid.NewGuid():N}.db");
        try
        {
            await using var store = new DevOpsMigrationPlatform.Infrastructure.Agent.WorkItems.Identity.SqliteIdMapStore(dbPath);
            await store.InitializeAsync(CancellationToken.None);
            var sut = new WorkItemResolutionProcessor(
                _mockTarget.Object, store, _mockCheckpointing.Object, _mockIdentityMapping.Object,
                NullLogger<WorkItemResolutionProcessor>.Instance, "https://dev.azure.com/contoso", "Shop",
                moduleExtensions: new[] { new CommentsWorkItemExtension(Options.Create(new CommentsExtensionOptions()), TestConnectorCapabilities.All) },
                package: _mockPackage.Object, extensionStages: Array.Empty<WorkItemRevisionStage>());

            foreach (var (folder, json) in revisions)
            {
                SetupPackageText($"{folder}/revision.json", json);
                await sut.ImportRevisionAsync(folder, null, _mockResolutionStrategy.Object, CancellationToken.None);
            }

            var link = removed!.RelatedLinks.Single();
            Assert.AreEqual("System.LinkTypes.Hierarchy-Reverse", link.ArtifactLinkType);
            Assert.AreEqual(102, link.RelatedWorkItemId);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            System.IO.File.Delete(dbPath);
        }
    }

    // ── ProcessAsync_NewItem_RecordsItsLinksButNotTheProvenanceMarker ─────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_NewItem_RecordsItsLinksButNotTheProvenanceMarker()
    {
        // #232: the provenance hyperlink is not a source link, so a later revision never removes it.
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[{"ArtifactLinkType":"Hyperlink","Location":"https://keep.example"}],"EmbeddedImages":[]}""";
        SetupRevisionJson(json);
        SetupNoMapping();
        SetupCursorWrites();
        IReadOnlyCollection<string>? recorded = null;
        _mockIdMapStore.Setup(s => s.SetAppliedLinkKeysAsync(1, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyCollection<string>, CancellationToken>((_, keys, _) => recorded = keys)
            .Returns(Task.CompletedTask);
        _mockResolutionStrategy.Setup(s => s.ResolveSingleAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        _mockResolutionStrategy.Setup(s => s.ProvenanceFor(1)).Returns(new ImportProvenance(
            Array.Empty<WorkItemField>(),
            new[] { new HyperlinkWorkItemLink { ArtifactLinkType = "Hyperlink", Location = "https://source.example/_workitems/edit/1" } }));
        SetupTargetCreate(newTargetId: 99);
        _mockIdMapStore.SetupSequence(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null)
            .ReturnsAsync(99);

        var sut = CreateSut(extensionStages: Array.Empty<WorkItemRevisionStage>());
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        CollectionAssert.AreEquivalent(new[] { "H|https://keep.example" }, recorded!.ToArray());
    }

    // ── ProcessAsync_WhenWorkItemAlreadyMapped_DoesNotCreateDuplicate ─────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenWorkItemAlreadyMapped_DoesNotCreateDuplicate()
    {
        SetupRevisionJson();
        _mockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(77);
        _mockIdMapStore
            .Setup(s => s.GetAttachmentIdAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        SetupCursorWrites();
        SetupTargetFieldsAndLinks(targetId: 77);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockTarget.Verify(t => t.CreateFromRevisionAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<PendingAttachment>>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockTarget.Verify(t => t.ApplyRevisionAsync(77, It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenScopedRevisionLookupMisses_FallsBackToDirectRelativePath()
    {
        var suffixPath = "2024-01-01/00000638000000000001-1-0/revision.json";

        _mockPackage
            .Setup(p => p.RequestContentAsync(
                It.Is<PackageContentContext>(c =>
                    c.Address != null &&
                    string.Equals(c.Address.RelativePath, suffixPath, StringComparison.Ordinal) &&
                    !string.IsNullOrWhiteSpace(c.Organisation)),
                It.IsAny<CancellationToken>()))
            .Returns(() => ToPayload(null));

        _mockPackage
            .Setup(p => p.RequestContentAsync(
                It.Is<PackageContentContext>(c =>
                    c.Address != null &&
                    string.Equals(c.Address.RelativePath, suffixPath, StringComparison.Ordinal) &&
                    string.IsNullOrWhiteSpace(c.Organisation)),
                It.IsAny<CancellationToken>()))
            .Returns(() => ToPayload(_minimalRevisionJson));

        SetupPackageText($"{Folder}/comment.json", null);
        SetupNoMapping();
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        SetupTargetFieldsAndLinks(targetId: 10);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockTarget.Verify(t => t.ApplyRevisionAsync(10, It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── ProcessAsync_LinksAlwaysApplied_StageC ────────────────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_LinksAlwaysApplied_StageB()
    {
        // Links are now part of the combined ApplyRevisionAsync call in Stage B.
        SetupRevisionJson();
        SetupNoMapping();
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();

        _mockIdMapStore.Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(10);
        _mockTarget.Setup(t => t.WorkItemExistsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mockTarget.Setup(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockTarget.Verify(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()), Times.Once,
            "Links must always be applied — they are part of the combined ApplyRevisionAsync call.");
    }

    // ── ProcessAsync_AttachmentsAlwaysAttempted_StageD ───────────────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_AttachmentsAlwaysAttempted_StageB()
    {
        // Attachments are now part of the combined ApplyRevisionAsync call in Stage B.
        // (With no attachments in revision.json, no binary upload calls are made but the stage runs.)
        SetupRevisionJson();
        SetupNoMapping();
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        SetupApplyRevision(targetId: 10);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        // No attachments in minimal revision JSON, so no binary upload calls — but stage ran without error.
        _mockTarget.Verify(t => t.UploadAttachmentAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<System.IO.Stream>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── ProcessAsync_WhenResumingFromAppliedFields_SkipsStagesAandB ──────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenResumingFromAppliedLinks_SkipsCreatedOrUpdatedAndAppliedFields()
    {
        // AppliedLinks is now subsumed by AppliedFields (the combined stage).
        // Resuming at AppliedLinks means the combined B stage already ran — so everything is skipped.
        SetupRevisionJson();
        _mockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(50); // already mapped
        SetupCursorWrites();
        SetupApplyRevision(targetId: 50);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, CursorStage.AppliedLinks, _mockResolutionStrategy.Object, CancellationToken.None);

        // Stage A and B should both be skipped (AppliedLinks > AppliedFields lexicographically)
        _mockTarget.Verify(t => t.CreateFromRevisionAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<PendingAttachment>>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockTarget.Verify(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── ProcessAsync_WhenIdentityFieldPresent_ResolvesViaService ─────────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenIdentityFieldPresent_ResolvesViaIdentityMappingService()
    {
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"},{"ReferenceName":"System.AssignedTo","Value":"source@example.com"}],"Attachments":[],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        SetupPackageText($"{Folder}/revision.json", json);
        // Comments stage always runs (Enabled=true by default); return null so no comments are posted.
        SetupPackageText($"{Folder}/comment.json", null);

        _mockIdentityMapping
            .Setup(s => s.Translate("source@example.com", It.IsAny<IdentityTranslationMap>()))
            .Returns("target@example.com");

        SetupNoMapping();
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();

        IReadOnlyList<WorkItemField>? capturedFields = null;
        _mockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);
        _mockTarget
            .Setup(t => t.WorkItemExistsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyList<WorkItemField>, IReadOnlyList<RelatedWorkItemLink>, IReadOnlyList<ExternalWorkItemLink>, IReadOnlyList<HyperlinkWorkItemLink>, IReadOnlyList<AttachmentUploadResult>, WorkItemRelations, CancellationToken>((_, fields, _, _, _, _, _, _) => capturedFields = fields)
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockIdentityMapping.Verify(s => s.Translate("source@example.com", It.IsAny<IdentityTranslationMap>()), Times.Once);
        Assert.IsNotNull(capturedFields);
        var assignedTo = capturedFields!.FirstOrDefault(f => f.ReferenceName == "System.AssignedTo");
        Assert.IsNotNull(assignedTo);
        Assert.AreEqual("target@example.com", assignedTo!.Value);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenIdentityValueAppearsInMultipleFields_ResolvesOnlyOncePerRevision()
    {
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"},{"ReferenceName":"System.AssignedTo","Value":"source@example.com"},{"ReferenceName":"System.ChangedBy","Value":"source@example.com"},{"ReferenceName":"System.CreatedBy","Value":"source@example.com"}],"Attachments":[],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        SetupPackageText($"{Folder}/revision.json", json);
        SetupPackageText($"{Folder}/comment.json", null);

        _mockIdentityMapping
            .Setup(s => s.Translate("source@example.com", It.IsAny<IdentityTranslationMap>()))
            .Returns("target@example.com");

        SetupNoMapping();
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();

        IReadOnlyList<WorkItemField>? capturedFields = null;
        _mockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);
        _mockTarget
            .Setup(t => t.WorkItemExistsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyList<WorkItemField>, IReadOnlyList<RelatedWorkItemLink>, IReadOnlyList<ExternalWorkItemLink>, IReadOnlyList<HyperlinkWorkItemLink>, IReadOnlyList<AttachmentUploadResult>, WorkItemRelations, CancellationToken>((_, fields, _, _, _, _, _, _) => capturedFields = fields)
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockIdentityMapping.Verify(s => s.Translate("source@example.com", It.IsAny<IdentityTranslationMap>()), Times.Once);
        Assert.IsNotNull(capturedFields);
        Assert.AreEqual("target@example.com", capturedFields!.Single(f => f.ReferenceName == "System.AssignedTo").Value);
        Assert.AreEqual("target@example.com", capturedFields.Single(f => f.ReferenceName == "System.ChangedBy").Value);
        Assert.AreEqual("target@example.com", capturedFields.Single(f => f.ReferenceName == "System.CreatedBy").Value);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenAreaPathIsExternalAndSkipEnabled_SkipsRevisionBeforeFieldReplay()
    {
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"},{"ReferenceName":"System.AreaPath","Value":"External\\Area"}],"Attachments":[],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        _mockPackage
            .Setup(p => p.RequestContentAsync(
                It.Is<PackageContentContext>(c => c.Address!.RelativePath.EndsWith("/revision.json", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<CancellationToken>()))
            .Returns(() => ToPayload(json));
        _mockPackage
            .Setup(p => p.RequestContentAsync(
                It.Is<PackageContentContext>(c => c.Address!.RelativePath.EndsWith("/comment.json", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<CancellationToken>()))
            .Returns(() => ToPayload(null));

        _mockIdMapStore
            .SetupSequence(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null)
            .ReturnsAsync(10);
        _mockIdMapStore
            .Setup(s => s.SetWorkItemMappingAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _mockIdMapStore
            .Setup(s => s.RecordSkippedRevisionAsync(1, "UnresolvablePath", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        SetupTargetCreate(newTargetId: 10);

        var nodeTranslationTool = new Mock<INodeTranslationTool>(MockBehavior.Strict);
        nodeTranslationTool
            .Setup(t => t.IsEnabled)
            .Returns(true);
        nodeTranslationTool
            .Setup(t => t.TranslatePath("System.AreaPath", @"External\Area", It.IsAny<ProjectMapping>()))
            .Returns(new PathTranslation(@"External\Area", false, false, true));

        var sut = new WorkItemResolutionProcessor(
            _mockTarget.Object,
            _mockIdMapStore.Object,
            _mockCheckpointing.Object,
            _mockIdentityMapping.Object,
            NullLogger<WorkItemResolutionProcessor>.Instance,
            "https://dev.azure.com/contoso",
            "Shop",
            moduleExtensions: new[] { new CommentsWorkItemExtension(Options.Create(new CommentsExtensionOptions()),
            DevOpsMigrationPlatform.Infrastructure.Agent.Tests.TestUtilities.TestConnectorCapabilities.All) },
            nodeStructureTool: nodeTranslationTool.Object,
            nodeStructureContext: new ProjectMapping("Source", "Target"),
            nodeStructureOptions: new NodeTranslationOptions { SkipOnUnresolvableArea = true },
            package: _mockPackage.Object);

        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        // #169: one source revision = one save. A revision skipped for an unresolvable path is
        // skipped before that save, so no empty work item is left on the target.
        _mockTarget.Verify(t => t.CreateFromRevisionAsync("Task", It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<PendingAttachment>>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockTarget.Verify(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockIdMapStore.Verify(s => s.RecordSkippedRevisionAsync(1, "UnresolvablePath", It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenNodeTranslationToolIsNotConfigured_PreservesOriginalNodeFields()
    {
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"},{"ReferenceName":"System.AreaPath","Value":"External\\Area"},{"ReferenceName":"System.IterationPath","Value":"External\\Iteration"}],"Attachments":[],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        SetupPackageText($"{Folder}/revision.json", json);
        SetupPackageText($"{Folder}/comment.json", null);
        SetupNoMapping();
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();

        IReadOnlyList<WorkItemField>? capturedFields = null;
        _mockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);
        _mockTarget
            .Setup(t => t.WorkItemExistsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyList<WorkItemField>, IReadOnlyList<RelatedWorkItemLink>, IReadOnlyList<ExternalWorkItemLink>, IReadOnlyList<HyperlinkWorkItemLink>, IReadOnlyList<AttachmentUploadResult>, WorkItemRelations, CancellationToken>((_, fields, _, _, _, _, _, _) => capturedFields = fields)
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        Assert.IsNotNull(capturedFields);
        Assert.AreEqual(@"External\Area", capturedFields!.Single(f => f.ReferenceName == "System.AreaPath").Value);
        Assert.AreEqual(@"External\Iteration", capturedFields.Single(f => f.ReferenceName == "System.IterationPath").Value);
        _mockIdMapStore.Verify(s => s.RecordSkippedRevisionAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenFieldTransformToolIsNotConfigured_PreservesInputFieldValues()
    {
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"},{"ReferenceName":"System.Title","Value":"Title Before Import"}],"Attachments":[],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        SetupPackageText($"{Folder}/revision.json", json);
        SetupPackageText($"{Folder}/comment.json", null);
        SetupNoMapping();
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();

        IReadOnlyList<WorkItemField>? capturedFields = null;
        _mockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);
        _mockTarget
            .Setup(t => t.WorkItemExistsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyList<WorkItemField>, IReadOnlyList<RelatedWorkItemLink>, IReadOnlyList<ExternalWorkItemLink>, IReadOnlyList<HyperlinkWorkItemLink>, IReadOnlyList<AttachmentUploadResult>, WorkItemRelations, CancellationToken>((_, fields, _, _, _, _, _, _) => capturedFields = fields)
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        Assert.IsNotNull(capturedFields);
        Assert.AreEqual("Title Before Import", capturedFields!.Single(f => f.ReferenceName == "System.Title").Value);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenRevisionJsonUsesAttachmentMetadataAliases_ReplaysAttachmentUsingParsedMetadata()
    {
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"}],"Attachments":[{"id":"att-1","name":"evidence.zip","contentType":"application/zip","size":12,"binaryFile":"attachments/evidence.zip"}],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[]}""";
        SetupPackageText($"{Folder}/revision.json", json);
        SetupPackageText($"{Folder}/comment.json", null);
        SetupPackageBinary($"{Folder}/attachments/evidence.zip", [1, 2, 3]);
        _mockPackage
            .Setup(p => p.EnumerateContentAsync(
                It.IsAny<PackageContentContext>(),
                It.IsAny<CancellationToken>()))
            .Returns(EnumeratePaths($"{Folder}/attachments/evidence.zip"));

        SetupNoMapping();
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        SetupApplyRevision(targetId: 10);

        _mockTarget
            .Setup(t => t.UploadAttachmentAsync(10, "evidence.zip", It.IsAny<System.IO.Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("simulated://10/evidence.zip");
        _mockIdMapStore
            .Setup(s => s.SetAttachmentMappingAsync(1, 0, "attachments/evidence.zip", "simulated://10/evidence.zip", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockTarget.Verify(t => t.UploadAttachmentAsync(10, "evidence.zip", It.IsAny<System.IO.Stream>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockIdMapStore.Verify(
            s => s.SetAttachmentMappingAsync(1, 0, "attachments/evidence.zip", "simulated://10/evidence.zip", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SetupRevisionJson(string? json = null)
    {
        SetupPackageText($"{Folder}/revision.json", json ?? _minimalRevisionJson);
        SetupPackageText($"{Folder}/comment.json", null);
    }

    private void SetupPackageText(string path, string? content)
    {
        _mockPackage
            .Setup(p => p.RequestContentAsync(It.Is<PackageContentContext>(c => MatchesContextPath(c, path)), It.IsAny<CancellationToken>()))
            .Returns(() => ToPayload(content));
    }

    private void SetupPackageBinary(string path, byte[] content)
    {
        _mockPackage
            .Setup(p => p.RequestContentBinaryAsync(It.Is<PackageContentContext>(c => MatchesContextPath(c, path)), It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult<System.IO.Stream?>(new System.IO.MemoryStream(content, writable: false)));
    }

    private static bool MatchesContextPath(PackageContentContext context, string expectedPath)
    {
        var actual = context.Address?.RelativePath;
        if (string.IsNullOrWhiteSpace(actual))
            return false;

        if (string.Equals(actual, expectedPath, StringComparison.Ordinal))
            return true;

        var normalizedExpected = expectedPath.Replace('\\', '/');
        var suffix = normalizedExpected.StartsWith("WorkItems/", StringComparison.OrdinalIgnoreCase)
            ? normalizedExpected["WorkItems/".Length..]
            : normalizedExpected;

        return string.Equals(actual, suffix, StringComparison.Ordinal);
    }

    private static ValueTask<PackagePayload?> ToPayload(string? content)
    {
        if (content is null)
            return ValueTask.FromResult<PackagePayload?>(null);

        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        return ValueTask.FromResult<PackagePayload?>(new PackagePayload(new System.IO.MemoryStream(bytes, writable: false), "application/json"));
    }

    private void SetupNoMapping()
    {
        _mockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);
        _mockIdMapStore
            .Setup(s => s.SetWorkItemMappingAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _mockIdMapStore
            .Setup(s => s.GetAttachmentIdAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        SetupAppliedLinkKeys();
    }

    private void SetupAppliedLinkKeys()
    {
        _mockIdMapStore
            .Setup(s => s.GetAppliedLinkKeysAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
        _mockIdMapStore
            .Setup(s => s.SetAppliedLinkKeysAsync(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private void SetupTargetCreate(int newTargetId)
    {
        _mockTarget
            .Setup(t => t.CreateFromRevisionAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<PendingAttachment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportedWorkItemResult { TargetWorkItemId = newTargetId, IsNewlyCreated = true });
    }

    private void SetupTargetFieldsAndLinks(int targetId)
        => SetupApplyRevision(targetId);

    private void SetupApplyRevision(int targetId)
    {
        SetupAppliedLinkKeys();
        _mockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetId);
        _mockTarget
            .Setup(t => t.WorkItemExistsAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockTarget
            .Setup(t => t.ApplyRevisionAsync(targetId, It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // ── ProcessAsync_WhenInjectedStageListIsEmpty_SkipsAllExtensionStages ───────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenInjectedStageListIsEmpty_SkipsAllExtensionStages()
    {
        SetupRevisionJson();
        _mockIdMapStore
            .SetupSequence(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null)
            .ReturnsAsync(10);
        _mockIdMapStore.Setup(s => s.SetWorkItemMappingAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        _mockTarget.Setup(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockTarget.Setup(t => t.WorkItemExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var sut = CreateSut(extensionStages: Array.Empty<WorkItemRevisionStage>());
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockTarget.Verify(t => t.UploadAttachmentAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<System.IO.Stream>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockTarget.Verify(t => t.CreateCommentAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── ProcessAsync_WhenResumingFromAppliedComments_SkipsCommentStage ─────────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenResumingFromAppliedComments_SkipsCommentStage()
    {
        SetupRevisionJson();
        _mockIdMapStore
            .Setup(s => s.GetTargetWorkItemIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(55);
        _mockIdMapStore
            .Setup(s => s.GetAttachmentIdAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        SetupCursorWrites();
        SetupTargetFieldsAndLinks(targetId: 55);

        var sut = CreateSut();
        await sut.ImportRevisionAsync(Folder, CursorStage.AppliedComments, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockTarget.Verify(t => t.CreateCommentAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── ProcessAsync_WhenEmbeddedImagesDisabled_DoesNotUploadEmbeddedImages ──────

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ProcessAsync_WhenEmbeddedImagesDisabled_DoesNotUploadEmbeddedImages()
    {
        var json = """{"WorkItemId":1,"RevisionIndex":0,"Fields":[{"ReferenceName":"System.WorkItemType","Value":"Task"},{"ReferenceName":"System.Description","Value":"<img src=\"embedded://img-1\"/>"}],"Attachments":[],"RelatedLinks":[],"ExternalLinks":[],"Hyperlinks":[],"EmbeddedImages":[{"id":"img-1","binaryFile":"embedded/img-1.png"}]}""";
        SetupPackageText($"{Folder}/revision.json", json);
        SetupPackageText($"{Folder}/comment.json", null);
        SetupNoMapping();
        SetupTargetCreate(newTargetId: 10);
        SetupCursorWrites();
        SetupResolutionStrategyNoOp();
        SetupTargetFieldsAndLinks(targetId: 10);

        var disabledEmbeddedImages = new DevOpsMigrationPlatform.Abstractions.Options.EmbeddedImagesExtensionOptionsConfig { Enabled = false };
        _mockTarget.Setup(t => t.ApplyRevisionAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<WorkItemField>>(), It.IsAny<IReadOnlyList<RelatedWorkItemLink>>(), It.IsAny<IReadOnlyList<ExternalWorkItemLink>>(), It.IsAny<IReadOnlyList<HyperlinkWorkItemLink>>(), It.IsAny<IReadOnlyList<AttachmentUploadResult>>(), It.IsAny<WorkItemRelations>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var sut = CreateSut(embeddedImagesOptions: disabledEmbeddedImages);
        await sut.ImportRevisionAsync(Folder, null, _mockResolutionStrategy.Object, CancellationToken.None);

        _mockTarget.Verify(
            t => t.UploadEmbeddedImageAsync(It.IsAny<string>(), It.IsAny<System.IO.Stream>(), It.IsAny<CancellationToken>()),
            Times.Never,
            "EmbeddedImages disabled — UploadEmbeddedImageAsync must not be called.");
    }

    private void SetupCursorWrites()
    {
        SetupAppliedLinkKeys();
        _mockCheckpointing
            .Setup(s => s.WriteCursorAsync("import.workitems", It.IsAny<CursorEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private void SetupResolutionStrategyNoOp()
    {
        _mockResolutionStrategy
            .Setup(s => s.ResolveSingleAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);
        _mockResolutionStrategy
            .Setup(s => s.ProvenanceFor(It.IsAny<int>()))
            .Returns(ImportProvenance.Empty);
    }

    private static async IAsyncEnumerable<string> EnumeratePaths(params string[] paths)
    {
        foreach (var path in paths)
        {
            yield return path;
            await Task.Yield();
        }
    }
}
