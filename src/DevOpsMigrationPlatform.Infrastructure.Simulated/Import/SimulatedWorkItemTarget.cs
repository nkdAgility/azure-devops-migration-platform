// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions;
using DevOpsMigrationPlatform.Abstractions.Agent.WorkItems;

namespace DevOpsMigrationPlatform.Infrastructure.Simulated.Import;

/// <summary>
/// In-memory <see cref="IWorkItemTarget"/> for offline testing with <c>target.type: Simulated</c>.
/// Accepts all work items without writing to any external system.
/// Validates input, assigns sequential target IDs, and logs operations internally.
/// </summary>
public sealed class SimulatedWorkItemTarget : IWorkItemTarget
{
    private static readonly string[] DefaultKnownWorkItemTypes =
    [
        "Bug",
        "Task",
        "User Story",
        "Feature",
        "Epic",
        "Issue",
        "Product Backlog Item"
    ];

    private int _nextId = 1;
    private readonly object _lock = new();
    private readonly HashSet<string> _knownWorkItemTypes;
    private readonly Dictionary<int, Dictionary<string, object?>> _workItems = new();
    private readonly Dictionary<int, List<SimulatedAttachment>> _attachmentsByWorkItem = new();
    private readonly Dictionary<string, byte[]> _embeddedImages = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, SimulatedLinks> _linksByWorkItem = new();

    public SimulatedWorkItemTarget()
        : this(DefaultKnownWorkItemTypes)
    {
    }

    internal SimulatedWorkItemTarget(IEnumerable<string> knownWorkItemTypes)
    {
        _knownWorkItemTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var workItemType in knownWorkItemTypes)
        {
            if (string.IsNullOrWhiteSpace(workItemType))
            {
                continue;
            }

            _knownWorkItemTypes.Add(workItemType.Trim());
        }
    }

    /// <inheritdoc/>
    public Task<ImportedWorkItemResult> CreateWorkItemAsync(
        string workItemType,
        IReadOnlyList<WorkItemField> fields,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(workItemType))
            throw new ArgumentException("workItemType must not be empty.", nameof(workItemType));

        int assignedId;
        lock (_lock)
        {
            assignedId = _nextId++;
            var fieldState = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in fields)
            {
                if (string.IsNullOrWhiteSpace(field.ReferenceName))
                {
                    continue;
                }

                fieldState[field.ReferenceName] = field.Value;
            }

            _workItems[assignedId] = fieldState;
        }

        return Task.FromResult(new ImportedWorkItemResult
        {
            TargetWorkItemId = assignedId,
            IsNewlyCreated = true
        });
    }

    /// <inheritdoc/>
    public Task UpdateFieldsAsync(
        int targetWorkItemId,
        IReadOnlyList<WorkItemField> fields,
        CancellationToken ct)
    {
        if (targetWorkItemId <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWorkItemId));
        lock (_lock)
        {
            if (!_workItems.TryGetValue(targetWorkItemId, out var fieldState))
            {
                throw new InvalidOperationException($"Simulated target work item {targetWorkItemId} does not exist.");
            }

            foreach (var field in fields)
            {
                if (string.IsNullOrWhiteSpace(field.ReferenceName))
                {
                    continue;
                }

                fieldState[field.ReferenceName] = field.Value;
            }
        }
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task AddLinksAsync(
        int targetWorkItemId,
        IReadOnlyList<RelatedWorkItemLink> relatedLinks,
        IReadOnlyList<ExternalWorkItemLink> externalLinks,
        IReadOnlyList<HyperlinkWorkItemLink> hyperlinks,
        CancellationToken ct)
    {
        if (targetWorkItemId <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWorkItemId));
        lock (_lock)
            LinksOf(targetWorkItemId).Add(relatedLinks, externalLinks, hyperlinks);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task<ImportedWorkItemResult> CreateFromRevisionAsync(
        string workItemType,
        IReadOnlyList<WorkItemField> fields,
        IReadOnlyList<RelatedWorkItemLink> relatedLinks,
        IReadOnlyList<ExternalWorkItemLink> externalLinks,
        IReadOnlyList<HyperlinkWorkItemLink> hyperlinks,
        IReadOnlyList<PendingAttachment> attachments,
        CancellationToken ct)
    {
        // Read the binaries first, then create the item and add everything in one step (#169).
        var binaries = new List<SimulatedAttachment>(attachments.Count);
        // Package paths of the attachments actually read, kept with each read (PR #222 review).
        var storedPaths = new List<(string Path, string FileName)>(attachments.Count);
        foreach (var attachment in attachments)
        {
            using var content = await attachment.OpenAsync(ct).ConfigureAwait(false);
            if (content is not null)
            {
                binaries.Add(new SimulatedAttachment(attachment.FileName, ReadAllBytes(content)));
                if (attachment.RelativePath is not null)
                    storedPaths.Add((attachment.RelativePath, attachment.FileName));
            }
        }

        var created = await CreateWorkItemAsync(workItemType, fields, ct).ConfigureAwait(false);
        lock (_lock)
        {
            if (!_attachmentsByWorkItem.TryGetValue(created.TargetWorkItemId, out var stored))
            {
                stored = new List<SimulatedAttachment>();
                _attachmentsByWorkItem[created.TargetWorkItemId] = stored;
            }
            stored.AddRange(binaries);
            LinksOf(created.TargetWorkItemId).Add(relatedLinks, externalLinks, hyperlinks);
        }
        // Same deterministic ID as UploadAttachmentAsync gives.
        var createdAttachments = storedPaths
            .Select(stored => new CreatedAttachment(
                stored.Path, $"simulated://{created.TargetWorkItemId}/{Uri.EscapeDataString(stored.FileName)}"))
            .ToList();
        return created with { CreatedAttachments = createdAttachments };
    }
    /// <inheritdoc/>
    public Task ApplyRevisionAsync(
        int targetWorkItemId,
        IReadOnlyList<WorkItemField> fields,
        IReadOnlyList<RelatedWorkItemLink> relatedLinks,
        IReadOnlyList<ExternalWorkItemLink> externalLinks,
        IReadOnlyList<HyperlinkWorkItemLink> hyperlinks,
        IReadOnlyList<AttachmentUploadResult> attachmentResults,
        WorkItemRelations removedLinks,
        CancellationToken ct)
    {
        if (targetWorkItemId <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWorkItemId));
        lock (_lock)
        {
            if (!_workItems.TryGetValue(targetWorkItemId, out var fieldState))
                throw new InvalidOperationException($"Simulated target work item {targetWorkItemId} does not exist.");

            // ADR 0037: removals first, then adds, in the one save.
            var links = LinksOf(targetWorkItemId);
            links.Remove(removedLinks);
            links.Add(relatedLinks, externalLinks, hyperlinks);

            foreach (var field in fields)
            {
                if (string.IsNullOrWhiteSpace(field.ReferenceName))
                    continue;
                fieldState[field.ReferenceName] = field.Value;
            }

            if (!_attachmentsByWorkItem.TryGetValue(targetWorkItemId, out var attachments))
            {
                attachments = new List<SimulatedAttachment>();
                _attachmentsByWorkItem[targetWorkItemId] = attachments;
            }

            foreach (var att in attachmentResults)
            {
                if (!string.IsNullOrEmpty(att.AttachmentUrl))
                    attachments.Add(new SimulatedAttachment(att.FileName, Array.Empty<byte>()));
            }
        }
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<string> UploadAttachmentAsync(
        int targetWorkItemId,
        string fileName,
        Stream content,
        CancellationToken ct)
    {
        if (targetWorkItemId <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWorkItemId));
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("fileName must not be empty.", nameof(fileName));
        if (content is null)
            throw new ArgumentNullException(nameof(content));

        var attachmentBytes = ReadAllBytes(content);

        lock (_lock)
        {
            if (!_workItems.ContainsKey(targetWorkItemId))
            {
                throw new InvalidOperationException($"Simulated target work item {targetWorkItemId} does not exist.");
            }

            if (!_attachmentsByWorkItem.TryGetValue(targetWorkItemId, out var attachments))
            {
                attachments = new List<SimulatedAttachment>();
                _attachmentsByWorkItem[targetWorkItemId] = attachments;
            }

            attachments.Add(new SimulatedAttachment(fileName, attachmentBytes));
        }

        // Deterministic fake attachment ID: simulated://<wid>/<fileName>
        var fakeId = $"simulated://{targetWorkItemId}/{Uri.EscapeDataString(fileName)}";
        return Task.FromResult(fakeId);
    }

    /// <inheritdoc/>
    public Task<string> UploadEmbeddedImageAsync(
        string fileName,
        Stream content,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("fileName must not be empty.", nameof(fileName));
        if (content is null)
            throw new ArgumentNullException(nameof(content));

        var imageBytes = ReadAllBytes(content);
        var escapedFileName = Uri.EscapeDataString(fileName);
        lock (_lock)
        {
            _embeddedImages[escapedFileName] = imageBytes;
        }

        var fakeUrl = $"https://simulated.dev.azure.com/attachments/{escapedFileName}";
        return Task.FromResult(fakeUrl);
    }

    /// <inheritdoc/>
    public Task CreateCommentAsync(
        int targetWorkItemId,
        string text,
        CancellationToken ct)
    {
        if (targetWorkItemId <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWorkItemId));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<WorkItemRelations> GetExistingRelationsAsync(
        int targetWorkItemId,
        CancellationToken ct)
    {
        lock (_lock)
            return Task.FromResult(_linksByWorkItem.TryGetValue(targetWorkItemId, out var links) ? links.Snapshot() : new WorkItemRelations());
    }

    private SimulatedLinks LinksOf(int targetWorkItemId)
    {
        if (!_linksByWorkItem.TryGetValue(targetWorkItemId, out var links))
        {
            links = new SimulatedLinks();
            _linksByWorkItem[targetWorkItemId] = links;
        }
        return links;
    }

    /// <inheritdoc/>
    public Task<bool> WorkItemTypeExistsAsync(string workItemType, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(workItemType))
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(_knownWorkItemTypes.Contains(workItemType.Trim()));
    }

    /// <inheritdoc/>
    public Task<bool> WorkItemExistsAsync(int targetWorkItemId, CancellationToken ct)
    {
        if (targetWorkItemId <= 0)
        {
            return Task.FromResult(false);
        }

        lock (_lock)
        {
            return Task.FromResult(_workItems.ContainsKey(targetWorkItemId));
        }
    }

    private static byte[] ReadAllBytes(Stream content)
    {
        long originalPosition = 0;
        var canRestorePosition = content.CanSeek;
        if (canRestorePosition)
        {
            originalPosition = content.Position;
        }

        try
        {
            if (content is MemoryStream memoryStream)
            {
                return memoryStream.ToArray();
            }

            using var copied = new MemoryStream();
            content.CopyTo(copied);
            return copied.ToArray();
        }
        finally
        {
            if (canRestorePosition)
            {
                content.Position = originalPosition;
            }
        }
    }

    private sealed record SimulatedAttachment(string FileName, byte[] Content);

    /// <summary>The links on one simulated work item, one per link type and target.</summary>
    private sealed class SimulatedLinks
    {
        private readonly List<RelatedWorkItemLink> _related = new();
        private readonly List<ExternalWorkItemLink> _external = new();
        private readonly List<HyperlinkWorkItemLink> _hyperlinks = new();

        public void Add(IReadOnlyList<RelatedWorkItemLink> related, IReadOnlyList<ExternalWorkItemLink> external, IReadOnlyList<HyperlinkWorkItemLink> hyperlinks)
        {
            foreach (var r in related)
                if (!_related.Exists(e => SameRelated(e, r))) _related.Add(r);
            foreach (var x in external)
                if (!_external.Exists(e => SameExternal(e, x))) _external.Add(x);
            foreach (var h in hyperlinks)
                if (!_hyperlinks.Exists(e => SameHyperlink(e, h))) _hyperlinks.Add(h);
        }

        public void Remove(WorkItemRelations removed)
        {
            foreach (var r in removed.RelatedLinks) _related.RemoveAll(e => SameRelated(e, r));
            foreach (var x in removed.ExternalLinks) _external.RemoveAll(e => SameExternal(e, x));
            foreach (var h in removed.Hyperlinks) _hyperlinks.RemoveAll(e => SameHyperlink(e, h));
        }

        public WorkItemRelations Snapshot() => new()
        {
            RelatedLinks = _related.ToArray(),
            ExternalLinks = _external.ToArray(),
            Hyperlinks = _hyperlinks.ToArray()
        };

        private static bool SameRelated(RelatedWorkItemLink a, RelatedWorkItemLink b)
            => a.RelatedWorkItemId == b.RelatedWorkItemId && string.Equals(a.ArtifactLinkType, b.ArtifactLinkType, StringComparison.OrdinalIgnoreCase);

        private static bool SameExternal(ExternalWorkItemLink a, ExternalWorkItemLink b)
            => string.Equals(a.LinkedArtifactUri, b.LinkedArtifactUri, StringComparison.OrdinalIgnoreCase);

        private static bool SameHyperlink(HyperlinkWorkItemLink a, HyperlinkWorkItemLink b)
            => string.Equals(a.Location, b.Location, StringComparison.OrdinalIgnoreCase);
    }
}
