// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions.Agent.WorkItems;
using DevOpsMigrationPlatform.Infrastructure.Simulated.Import;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.Infrastructure.Simulated.Tests.Import;

/// <summary>
/// #169: the Simulated connector implements create-from-revision (one source revision = one save).
/// </summary>
[TestClass]
public class SimulatedWorkItemTargetCreateFromRevisionTests
{
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task CreateFromRevisionAsync_CreatesTheItem_AndReadsEachAttachmentOnce()
    {
        var target = new SimulatedWorkItemTarget();
        var opened = 0;

        var result = await target.CreateFromRevisionAsync(
            "Task",
            [new WorkItemField { ReferenceName = "System.Title", Value = "E2E169" }],
            [],
            [],
            [],
            [new PendingAttachment("screenshot.png", _ => { opened++; return Task.FromResult<Stream?>(new MemoryStream(new byte[] { 1, 2 })); })],
            CancellationToken.None);

        Assert.IsTrue(result.IsNewlyCreated);
        Assert.IsTrue(await target.WorkItemExistsAsync(result.TargetWorkItemId, CancellationToken.None));
        Assert.AreEqual(1, opened);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task CreateFromRevisionAsync_ReportsEachStoredAttachmentByPackagePath()
    {
        var target = new SimulatedWorkItemTarget();

        var result = await target.CreateFromRevisionAsync(
            "Task",
            [new WorkItemField { ReferenceName = "System.Title", Value = "E2E169" }],
            [],
            [],
            [],
            [new PendingAttachment("a.png", _ => Task.FromResult<Stream?>(new MemoryStream(new byte[] { 1 }))) { RelativePath = "attachments/a.png" }],
            CancellationToken.None);

        Assert.AreEqual(1, result.CreatedAttachments.Count);
        Assert.AreEqual("attachments/a.png", result.CreatedAttachments[0].RelativePath);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task CreateFromRevisionAsync_SameFileNameOneMissing_ReportsOnlyTheStoredOne()
    {
        // PR #222 review: two attachments named a.png, only one with a binary; the missing one
        // must not get a mapping.
        var target = new SimulatedWorkItemTarget();

        var result = await target.CreateFromRevisionAsync(
            "Task",
            [new WorkItemField { ReferenceName = "System.Title", Value = "E2E169" }],
            [],
            [],
            [],
            [
                new PendingAttachment("a.png", _ => Task.FromResult<Stream?>(new MemoryStream(new byte[] { 1 }))) { RelativePath = "rev0/a.png" },
                new PendingAttachment("a.png", _ => Task.FromResult<Stream?>(null)) { RelativePath = "rev1/a.png" }
            ],
            CancellationToken.None);

        Assert.AreEqual("rev0/a.png", result.CreatedAttachments.Single().RelativePath);
        Assert.AreEqual($"simulated://{result.TargetWorkItemId}/a.png", result.CreatedAttachments[0].AttachmentId);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ApplyRevisionAsync_RemovesNamedLinks_AndKeepsTheRest()
    {
        // #232, R-AGT-029: the Simulated target records links, and a revision removes the ones named.
        var target = new SimulatedWorkItemTarget();
        var created = await target.CreateFromRevisionAsync(
            "Task",
            [new WorkItemField { ReferenceName = "System.Title", Value = "links" }],
            [new RelatedWorkItemLink { ArtifactLinkType = "System.LinkTypes.Related", RelatedWorkItemId = 202 }],
            [new ExternalWorkItemLink { ArtifactLinkType = "ArtifactLink", LinkedArtifactUri = "vstfs:///Git/Commit/x" }],
            [new HyperlinkWorkItemLink { ArtifactLinkType = "Hyperlink", Location = "https://keep.example" }, new HyperlinkWorkItemLink { ArtifactLinkType = "Hyperlink", Location = "https://gone.example" }],
            [],
            CancellationToken.None);

        await target.ApplyRevisionAsync(
            created.TargetWorkItemId, [], [], [], [], [],
            new WorkItemRelations
            {
                RelatedLinks = [new RelatedWorkItemLink { ArtifactLinkType = "System.LinkTypes.Related", RelatedWorkItemId = 202 }],
                Hyperlinks = [new HyperlinkWorkItemLink { Location = "https://gone.example" }]
            },
            CancellationToken.None);

        var links = await target.GetExistingRelationsAsync(created.TargetWorkItemId, CancellationToken.None);
        Assert.AreEqual(0, links.RelatedLinks.Count);
        Assert.AreEqual("vstfs:///Git/Commit/x", links.ExternalLinks.Single().LinkedArtifactUri);
        Assert.AreEqual("https://keep.example", links.Hyperlinks.Single().Location);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ApplyRevisionAsync_LinkRemovedThenReAdded_EndsWithTheLink()
    {
        // #232: a link the source dropped and later restored is back on the target.
        var target = new SimulatedWorkItemTarget();
        var related = new RelatedWorkItemLink { ArtifactLinkType = "System.LinkTypes.Related", RelatedWorkItemId = 202 };
        var created = await target.CreateFromRevisionAsync("Task", [], [related], [], [], [], CancellationToken.None);

        await target.ApplyRevisionAsync(created.TargetWorkItemId, [], [], [], [], [], new WorkItemRelations { RelatedLinks = [related] }, CancellationToken.None);
        Assert.AreEqual(0, (await target.GetExistingRelationsAsync(created.TargetWorkItemId, CancellationToken.None)).RelatedLinks.Count);

        await target.ApplyRevisionAsync(created.TargetWorkItemId, [], [related], [], [], [], new WorkItemRelations(), CancellationToken.None);
        Assert.AreEqual(202, (await target.GetExistingRelationsAsync(created.TargetWorkItemId, CancellationToken.None)).RelatedLinks.Single().RelatedWorkItemId);
    }

    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    [TestMethod]
    public async Task ApplyRevisionAsync_ChildReParented_EndsWithOnlyTheNewParent()
    {
        // #232: moving a child from P1 to P2 removes the P1 parent link in the same save that adds P2.
        const string parent = "System.LinkTypes.Hierarchy-Reverse";
        var target = new SimulatedWorkItemTarget();
        var created = await target.CreateFromRevisionAsync(
            "Task", [], [new RelatedWorkItemLink { ArtifactLinkType = parent, RelatedWorkItemId = 1 }], [], [], [], CancellationToken.None);

        await target.ApplyRevisionAsync(
            created.TargetWorkItemId, [],
            [new RelatedWorkItemLink { ArtifactLinkType = parent, RelatedWorkItemId = 2 }], [], [], [],
            new WorkItemRelations { RelatedLinks = [new RelatedWorkItemLink { ArtifactLinkType = parent, RelatedWorkItemId = 1 }] },
            CancellationToken.None);

        var links = await target.GetExistingRelationsAsync(created.TargetWorkItemId, CancellationToken.None);
        Assert.AreEqual(2, links.RelatedLinks.Single().RelatedWorkItemId);
    }
}
