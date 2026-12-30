// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions.Agent.WorkItems;
using Microsoft.Extensions.Logging;
using Microsoft.TeamFoundation.Framework.Client;
using Microsoft.TeamFoundation.WorkItemTracking.Client;

namespace DevOpsMigrationPlatform.Infrastructure.TfsObjectModel.WorkItems.WorkItemResolution;

/// <summary>
/// <see cref="IWorkItemTarget"/> backed by the TFS Object Model.
/// Connects to a TFS or Azure DevOps target project and creates/updates work items
/// using <see cref="WorkItemStore"/> APIs.
/// </summary>
public sealed class TfsWorkItemTarget : IWorkItemTarget, ITfsWorkItemQuery
{
    /// <inheritdoc/>
    /// <remarks>Object Model only, so TFS 2008 targets work (Martin, 2026-11-18). The
    /// <see cref="WorkItemCollection"/> pages from the server as it is enumerated.</remarks>
    public IEnumerable<(int Id, string? Value)> Query(string wiql, string fieldName)
    {
        foreach (WorkItem workItem in _store.Query(wiql))
        {
            var value = workItem.Fields.Contains(fieldName) ? workItem.Fields[fieldName].Value?.ToString() : null;
            yield return (workItem.Id, value);
        }
    }

    private static readonly HashSet<string> s_excludedFieldReferences = new(StringComparer.OrdinalIgnoreCase)
    {
        "System.TeamProject",
        "System.CreatedDate",
        "System.ChangedDate",
        "System.CreatedBy",
        "System.ChangedBy",
        "System.RevisedDate",
        "System.AuthorizedDate"
    };

    private readonly WorkItemStore _store;
    private readonly string _project;
    private readonly ILogger<TfsWorkItemTarget> _logger;

    public TfsWorkItemTarget(
        WorkItemStore store,
        string project,
        ILogger<TfsWorkItemTarget> logger)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _project = project ?? throw new ArgumentNullException(nameof(project));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public Task<ImportedWorkItemResult> CreateWorkItemAsync(
        string workItemType,
        IReadOnlyList<WorkItemField> fields,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var project = _store.Projects[_project];
        var wit = project.WorkItemTypes[workItemType];
        var workItem = wit.NewWorkItem();

        ApplyFields(workItem, fields);

        try
        {
            workItem.Save();
        }
        catch (ValidationException ex)
        {
            throw new ValidationException($"{ex.Message}. Invalid fields: {DescribeInvalidFields(workItem)}");
        }

        _logger.LogDebug("[TFS Import] Created work item {Id} of type '{Type}'.",
            workItem.Id, workItemType);

        return Task.FromResult(new ImportedWorkItemResult
        {
            TargetWorkItemId = workItem.Id,
            IsNewlyCreated = true
        });
    }

    /// <inheritdoc/>
    public Task UpdateFieldsAsync(
        int targetWorkItemId,
        IReadOnlyList<WorkItemField> fields,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var workItem = _store.GetWorkItem(targetWorkItemId);
        ApplyFields(workItem, fields);
        try
        {
            workItem.Save();
        }
        catch (ValidationException ex)
        {
            throw new ValidationException($"{ex.Message}. Invalid fields: {DescribeInvalidFields(workItem)}");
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
        ct.ThrowIfCancellationRequested();

        var workItem = _store.GetWorkItem(targetWorkItemId);
        var changed = AddLinksTo(workItem, relatedLinks, externalLinks, hyperlinks);

        if (changed)
            workItem.Save();

        return Task.CompletedTask;
    }

    /// <summary>
    /// Removes from <paramref name="workItem"/> each link that <paramref name="removedLinks"/> names;
    /// returns whether any was removed. The caller saves.
    /// </summary>
    private bool RemoveLinksFrom(WorkItem workItem, WorkItemRelations removedLinks)
    {
        var toRemove = new List<Link>();
        foreach (Link link in workItem.Links)
        {
            switch (link)
            {
                case WorkItemLink wil when removedLinks.RelatedLinks.Any(r => r.RelatedWorkItemId == wil.TargetId && SameEnd(r.ArtifactLinkType, wil.LinkTypeEnd)):
                case ExternalLink ext when removedLinks.ExternalLinks.Any(e => string.Equals(e.LinkedArtifactUri, ext.LinkedArtifactUri, StringComparison.OrdinalIgnoreCase)):
                case Hyperlink hyp when removedLinks.Hyperlinks.Any(h => string.Equals(h.Location, hyp.Location, StringComparison.OrdinalIgnoreCase)):
                    toRemove.Add(link);
                    break;
            }
        }

        foreach (var link in toRemove)
            workItem.Links.Remove(link);
        return toRemove.Count > 0;
    }

    private bool SameEnd(string artifactLinkType, WorkItemLinkTypeEnd? end)
    {
        if (end is null || string.IsNullOrWhiteSpace(artifactLinkType))
            return false;
        var named = ResolveLinkEnd(
            artifactLinkType,
            name => _store.WorkItemLinkTypes.Contains(name) ? _store.WorkItemLinkTypes[name].ForwardEnd : null,
            name => _store.WorkItemLinkTypes.LinkTypeEnds.Contains(name) ? _store.WorkItemLinkTypes.LinkTypeEnds[name] : null);
        return named is not null && named.Id == end.Id;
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
        ct.ThrowIfCancellationRequested();

        var project = _store.Projects[_project];
        var workItem = project.WorkItemTypes[workItemType].NewWorkItem();
        ApplyFields(workItem, fields);
        AddLinksTo(workItem, relatedLinks, externalLinks, hyperlinks);

        // TFS OM attaches files from disk; stage each binary as a temp file for the one save (#169).
        var tempFiles = new List<string>();
        // TFS identifies an attachment by its file name (see UploadAttachmentAsync).
        var stored = new List<CreatedAttachment>(attachments.Count);
        try
        {
            foreach (var attachment in attachments)
            {
                using var content = await attachment.OpenAsync(ct).ConfigureAwait(false);
                if (content is null) continue;
                var tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + "_" + attachment.FileName);
                using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                    await content.CopyToAsync(fs, 81920, ct).ConfigureAwait(false);
                tempFiles.Add(tempPath);
                workItem.Attachments.Add(new Attachment(tempPath, attachment.FileName));
                if (attachment.RelativePath is { } path)
                    stored.Add(new CreatedAttachment(path, attachment.FileName));
            }

            try
            {
                workItem.Save();
            }
            catch (ValidationException ex)
            {
                throw new ValidationException($"{ex.Message}. Invalid fields: {DescribeInvalidFields(workItem)}");
            }
        }
        finally
        {
            foreach (var path in tempFiles)
            {
                try { File.Delete(path); }
                catch { /* best-effort cleanup */ }
            }
        }

        _logger.LogDebug("[TFS Import] Created work item {Id} of type '{Type}' from one revision.", workItem.Id, workItemType);
        return new ImportedWorkItemResult { TargetWorkItemId = workItem.Id, IsNewlyCreated = true, CreatedAttachments = stored };
    }
    /// <summary>Adds the links to <paramref name="workItem"/> without saving it. Returns true when any was added.</summary>
    private bool AddLinksTo(
        WorkItem workItem,
        IReadOnlyList<RelatedWorkItemLink> relatedLinks,
        IReadOnlyList<ExternalWorkItemLink> externalLinks,
        IReadOnlyList<HyperlinkWorkItemLink> hyperlinks)
    {

        bool changed = false;

        // Related work item links. The package names a non-directional link by its link type
        // (System.LinkTypes.Related) and a directional one by its end (PR #222 review).
        foreach (var link in relatedLinks)
        {
            if (string.IsNullOrWhiteSpace(link.ArtifactLinkType))
                continue;

            var linkTypeEnd = ResolveLinkEnd(
                link.ArtifactLinkType,
                name => _store.WorkItemLinkTypes.Contains(name) ? _store.WorkItemLinkTypes[name].ForwardEnd : null,
                name => _store.WorkItemLinkTypes.LinkTypeEnds.Contains(name) ? _store.WorkItemLinkTypes.LinkTypeEnds[name] : null);
            if (linkTypeEnd is null)
            {
                _logger.LogWarning(
                    "[TFS Import] Unknown link type '{LinkType}' — skipping link on WI {Id}.",
                    link.ArtifactLinkType, workItem.Id);
                continue;
            }

            var relatedWorkItem = _store.GetWorkItem(link.RelatedWorkItemId);
            var wil = new WorkItemLink(linkTypeEnd, relatedWorkItem.Id);
            workItem.Links.Add(wil);
            changed = true;
        }

        // External (artifact) links
        foreach (var link in externalLinks)
        {
            if (string.IsNullOrWhiteSpace(link.LinkedArtifactUri))
                continue;

            var regInfo = _store.RegisteredLinkTypes;
            var linkType = regInfo
                .Cast<RegisteredLinkType>()
                .FirstOrDefault(rlt => string.Equals(
                    rlt.Name, link.ArtifactLinkType, StringComparison.OrdinalIgnoreCase));

            if (linkType == null)
            {
                _logger.LogWarning(
                    "[TFS Import] Unknown external link type '{LinkType}' — skipping on WI {Id}.",
                    link.ArtifactLinkType, workItem.Id);
                continue;
            }

            var extLink = new ExternalLink(linkType, link.LinkedArtifactUri)
            {
                Comment = link.Comment ?? string.Empty
            };
            workItem.Links.Add(extLink);
            changed = true;
        }

        // Hyperlinks
        foreach (var link in hyperlinks)
        {
            if (string.IsNullOrWhiteSpace(link.Location))
                continue;

            var hLink = new Hyperlink(link.Location)
            {
                Comment = link.Comment ?? string.Empty
            };
            workItem.Links.Add(hLink);
            changed = true;
        }

        return changed;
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
        // TFS Object Model does not support combining fields + links + attachments in a
        // single API call. Delegate to the existing separate methods internally.
        ct.ThrowIfCancellationRequested();
        UpdateFieldsAsync(targetWorkItemId, fields, ct).GetAwaiter().GetResult();
        // ADR 0037: the links the source dropped are removed in the same save as the adds, before them.
        var workItem = _store.GetWorkItem(targetWorkItemId);
        var removed = RemoveLinksFrom(workItem, removedLinks);
        var added = AddLinksTo(workItem, relatedLinks, externalLinks, hyperlinks);
        if (removed || added)
            workItem.Save();
        // Attachment relations are added implicitly by UploadAttachmentAsync for TFS OM
        // (it writes the file and saves the work item directly). At this point the binaries
        // have already been uploaded and attached by the caller via UploadAttachmentAsync,
        // so nothing more is needed here for attachments.
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task<string> UploadAttachmentAsync(
        int targetWorkItemId,
        string fileName,
        Stream content,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        // Write the stream to a temp file because TFS OM requires a file path.
        var tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + "_" + fileName);
        try
        {
            using (var fs = new FileStream(
                tempPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            {
                await content.CopyToAsync(fs, 81920, ct).ConfigureAwait(false);
            }

            var workItem = _store.GetWorkItem(targetWorkItemId);
            var attachment = new Attachment(tempPath, fileName);
            workItem.Attachments.Add(attachment);
            workItem.Save();

            // Return attachment URI — TFS uses the file name as identifier.
            return fileName;
        }
        finally
        {
            try { File.Delete(tempPath); }
            catch { /* best-effort cleanup */ }
        }
    }

    /// <inheritdoc/>
    public Task<string> UploadEmbeddedImageAsync(
        string fileName,
        Stream content,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        // TFS OM does not have a standalone image-upload API equivalent to ADO's $attachment endpoint.
        // Return an empty string — embedded image rewrites are skipped for TFS targets.
        _logger.LogDebug(
            "[TFS Import] UploadEmbeddedImageAsync is not supported on TFS targets — returning empty URL.");
        return Task.FromResult(string.Empty);
    }

    /// <inheritdoc/>
    public Task CreateCommentAsync(
        int targetWorkItemId,
        string text,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var workItem = _store.GetWorkItem(targetWorkItemId);
        workItem["System.History"] = text;
        workItem.Save();

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<WorkItemRelations> GetExistingRelationsAsync(
        int targetWorkItemId,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var workItem = _store.GetWorkItem(targetWorkItemId);

        var relatedLinks = workItem.Links
            .OfType<WorkItemLink>()
            .Select(l => new RelatedWorkItemLink
            {
                ArtifactLinkType = l.LinkTypeEnd?.Name ?? string.Empty,
                RelatedWorkItemId = l.TargetId,
                Comment = l.Comment
            })
            .ToArray();

        var externalLinks = workItem.Links
            .OfType<ExternalLink>()
            .Select(l => new ExternalWorkItemLink
            {
                ArtifactLinkType = l.ArtifactLinkType?.Name ?? string.Empty,
                LinkedArtifactUri = l.LinkedArtifactUri ?? string.Empty,
                Comment = l.Comment
            })
            .ToArray();

        var hyperlinks = workItem.Links
            .OfType<Hyperlink>()
            .Select(l => new HyperlinkWorkItemLink
            {
                ArtifactLinkType = "Hyperlink",
                Location = l.Location ?? string.Empty,
                Comment = l.Comment
            })
            .ToArray();

        return Task.FromResult(new WorkItemRelations
        {
            RelatedLinks = relatedLinks,
            ExternalLinks = externalLinks,
            Hyperlinks = hyperlinks
        });
    }

    /// <inheritdoc/>
    public Task<bool> WorkItemTypeExistsAsync(string workItemType, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var project = _store.Projects[_project];
        var exists = project.WorkItemTypes
            .Cast<Microsoft.TeamFoundation.WorkItemTracking.Client.WorkItemType>()
            .Any(wit => string.Equals(wit.Name, workItemType, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(exists);
    }

    /// <inheritdoc/>
    public Task<bool> WorkItemExistsAsync(int targetWorkItemId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            var workItem = _store.GetWorkItem(targetWorkItemId);
            return Task.FromResult(workItem != null);
        }
        catch (DeniedOrNotExistException)
        {
            return Task.FromResult(false);
        }
    }

    /// <summary>True for fields the target writes from the source revision; false for fields TFS computes.</summary>
    internal static bool IsWritten(string referenceName) => !s_excludedFieldReferences.Contains(referenceName);

    /// <summary>
    /// The link end for a package relation name: a link type reference name (non-directional,
    /// e.g. System.LinkTypes.Related) resolves to that type's forward end; otherwise the name is
    /// an end (directional, e.g. System.LinkTypes.Hierarchy-Forward). Null when neither matches.
    /// </summary>
    internal static TEnd? ResolveLinkEnd<TEnd>(string relationName, Func<string, TEnd?> forwardEndOfType, Func<string, TEnd?> endByName)
        where TEnd : class
        => forwardEndOfType(relationName) ?? endByName(relationName);

    private static void ApplyFields(WorkItem workItem, IReadOnlyList<WorkItemField> fields)
    {
        foreach (var field in fields)
        {
            if (string.IsNullOrWhiteSpace(field.ReferenceName))
                continue;
            if (s_excludedFieldReferences.Contains(field.ReferenceName))
                continue;

            try
            {
                workItem[field.ReferenceName] = field.Value;
            }
            catch
            {
                // Best-effort: skip fields that can't be set (e.g. read-only or unknown fields).
            }
        }
    }

    private static string DescribeInvalidFields(WorkItem workItem)
    {
        var builder = new StringBuilder();
        foreach (Field field in workItem.Fields)
        {
            if (field.IsValid)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                builder.Append("; ");
            }

            builder.Append(field.ReferenceName);
            builder.Append("=");
            builder.Append(field.Value?.ToString() ?? "<null>");
            builder.Append(" (");
            builder.Append(field.Status);
            builder.Append(')');
        }

        return builder.Length == 0 ? "<none>" : builder.ToString();
    }
}
