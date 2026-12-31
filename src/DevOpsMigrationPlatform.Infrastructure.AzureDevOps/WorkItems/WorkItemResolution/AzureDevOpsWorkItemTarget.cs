// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.VisualStudio.Services.WebApi.Patch;
using Microsoft.VisualStudio.Services.WebApi.Patch.Json;
using AttachmentUploadResult = DevOpsMigrationPlatform.Abstractions.Agent.WorkItems.AttachmentUploadResult;
using PlatformWorkItemField = DevOpsMigrationPlatform.Abstractions.Agent.WorkItems.WorkItemField;

namespace DevOpsMigrationPlatform.Infrastructure.AzureDevOps.WorkItems.WorkItemResolution;

/// <summary>
/// Azure DevOps SDK-backed implementation of <see cref="IWorkItemTarget"/>.
/// All <see cref="WorkItemTrackingHttpClient"/> calls are wrapped here.
/// Retry with exponential back-off is handled by the underlying VssConnection.
/// </summary>
internal sealed class AzureDevOpsWorkItemTarget : IWorkItemTarget, IDisposable
{
    private static readonly HashSet<string> s_nonWritableFieldReferences = new(StringComparer.OrdinalIgnoreCase)
    {
        "System.TeamProject",
        // Read-only or computed on the target; source values (node IDs, revision counters,
        // counts) are meaningless there and the server rejects them (#169, TF51541).
        // Area and iteration travel as translated paths; Parent travels as a link.
        "System.Id",
        "System.Rev",
        "System.AreaId",
        "System.IterationId",
        "System.NodeName",
        "System.Watermark",
        "System.AuthorizedAs",
        "System.AuthorizedDate",
        "System.RevisedDate",
        "System.Parent",
        "System.RelatedLinkCount",
        "System.ExternalLinkCount",
        "System.RemoteLinkCount",
        "System.HyperLinkCount",
        "System.AttachedFileCount",
        "System.CommentCount",
        "System.BoardColumn",
        "System.BoardColumnDone",
        "System.BoardLane"
    };

    private readonly WorkItemTrackingHttpClient _witClient;
    private readonly string _project;
    private readonly SemaphoreSlim _workItemTypeCacheLock = new(1, 1);
    private HashSet<string>? _cachedWorkItemTypes;
    private bool _disposed;

    /// <summary>Organisation URL used to establish the connection to this target.</summary>
    public string OrganisationUrl { get; }

    /// <summary>
    /// The URL a related-link relation must carry: Azure DevOps rejects a relative one with
    /// "Linking to a work item requires the full url" (#171).
    /// </summary>
    internal static string RelatedWorkItemUrl(string organisationUrl, int workItemId) =>
        $"{organisationUrl.TrimEnd('/')}/_apis/wit/workItems/{workItemId}";

    public AzureDevOpsWorkItemTarget(WorkItemTrackingHttpClient witClient, string project, string organisationUrl)
    {
        _witClient = witClient ?? throw new ArgumentNullException(nameof(witClient));
        _project = project ?? throw new ArgumentNullException(nameof(project));
        OrganisationUrl = organisationUrl ?? throw new ArgumentNullException(nameof(organisationUrl));
    }

    /// <inheritdoc/>
    public async Task<ImportedWorkItemResult> CreateWorkItemAsync(
        string workItemType,
        IReadOnlyList<PlatformWorkItemField> fields,
        CancellationToken ct)
    {
        ThrowIfDisposed();

        var patchDocument = BuildFieldPatch(fields, Operation.Add);
        var created = await _witClient
            .CreateWorkItemAsync(patchDocument, _project, workItemType, bypassRules: true, cancellationToken: ct)
            .ConfigureAwait(false);

        return new ImportedWorkItemResult
        {
            TargetWorkItemId = created.Id ?? throw new InvalidOperationException("Created work item has no ID."),
            IsNewlyCreated = true
        };
    }

    /// <inheritdoc/>
    public async Task UpdateFieldsAsync(
        int targetWorkItemId,
        IReadOnlyList<PlatformWorkItemField> fields,
        CancellationToken ct)
    {
        ThrowIfDisposed();

        var patchDocument = BuildFieldPatch(fields, Operation.Add);
        await _witClient
            .UpdateWorkItemAsync(patchDocument, targetWorkItemId, bypassRules: true, cancellationToken: ct)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task AddLinksAsync(
        int targetWorkItemId,
        IReadOnlyList<RelatedWorkItemLink> relatedLinks,
        IReadOnlyList<ExternalWorkItemLink> externalLinks,
        IReadOnlyList<HyperlinkWorkItemLink> hyperlinks,
        CancellationToken ct)
    {
        ThrowIfDisposed();

        var existing = await GetExistingRelationsAsync(targetWorkItemId, ct).ConfigureAwait(false);
        var existingRelatedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existingExternalUris = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existingHyperlinkUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var r in existing.RelatedLinks)
            existingRelatedIds.Add(r.RelatedWorkItemId.ToString());
        foreach (var e in existing.ExternalLinks)
            existingExternalUris.Add(e.LinkedArtifactUri ?? string.Empty);
        foreach (var h in existing.Hyperlinks)
            existingHyperlinkUrls.Add(h.Location ?? string.Empty);

        var patch = new JsonPatchDocument();

        foreach (var rel in relatedLinks)
        {
            if (existingRelatedIds.Contains(rel.RelatedWorkItemId.ToString())) continue;
            patch.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/relations/-",
                Value = new
                {
                    rel = rel.ArtifactLinkType,
                    url = RelatedWorkItemUrl(OrganisationUrl, rel.RelatedWorkItemId),
                    attributes = rel.Comment is not null ? new { comment = rel.Comment } : null
                }
            });
        }

        foreach (var ext in externalLinks)
        {
            if (string.IsNullOrEmpty(ext.LinkedArtifactUri) || existingExternalUris.Contains(ext.LinkedArtifactUri)) continue;
            patch.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/relations/-",
                Value = new
                {
                    rel = ext.ArtifactLinkType,
                    url = ext.LinkedArtifactUri,
                    attributes = ext.Comment is not null ? new { comment = ext.Comment } : null
                }
            });
        }

        foreach (var hyper in hyperlinks)
        {
            if (string.IsNullOrEmpty(hyper.Location) || existingHyperlinkUrls.Contains(hyper.Location)) continue;
            patch.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/relations/-",
                Value = new
                {
                    rel = "Hyperlink",
                    url = hyper.Location,
                    attributes = hyper.Comment is not null ? new { comment = hyper.Comment } : null
                }
            });
        }

        if (patch.Count == 0) return;

        await _witClient
            .UpdateWorkItemAsync(patch, targetWorkItemId, bypassRules: true, cancellationToken: ct)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<string> UploadAttachmentAsync(
        int targetWorkItemId,
        string fileName,
        Stream content,
        CancellationToken ct)
    {
        ThrowIfDisposed();

        var attachment = await _witClient
            .CreateAttachmentAsync(content, fileName: fileName, cancellationToken: ct)
            .ConfigureAwait(false);

        return attachment.Url
            ?? throw new InvalidOperationException($"Attachment upload for {fileName} returned no URL.");
    }

    /// <inheritdoc/>
    public async Task<ImportedWorkItemResult> CreateFromRevisionAsync(
        string workItemType,
        IReadOnlyList<PlatformWorkItemField> fields,
        IReadOnlyList<RelatedWorkItemLink> relatedLinks,
        IReadOnlyList<ExternalWorkItemLink> externalLinks,
        IReadOnlyList<HyperlinkWorkItemLink> hyperlinks,
        IReadOnlyList<PendingAttachment> attachments,
        CancellationToken ct)
    {
        ThrowIfDisposed();

        // Azure DevOps stores attachment binaries at project level, so they upload before the
        // work item exists; the create then carries everything in one save (#169).
        var uploaded = new List<AttachmentUploadResult>(attachments.Count);
        var stored = new List<CreatedAttachment>(attachments.Count);
        foreach (var attachment in attachments)
        {
            using var content = await attachment.OpenAsync(ct).ConfigureAwait(false);
            if (content is null) continue;
            var url = await UploadAttachmentAsync(0, attachment.FileName, content, ct).ConfigureAwait(false);
            uploaded.Add(new AttachmentUploadResult(url, attachment.FileName));
            if (attachment.RelativePath is { } path)
                stored.Add(new CreatedAttachment(path, url));
        }

        var patch = BuildFieldPatch(fields, Operation.Add);
        AddRelationOperations(patch, relatedLinks, externalLinks, hyperlinks, uploaded, existing: null);

        var created = await _witClient
            .CreateWorkItemAsync(patch, _project, workItemType, bypassRules: true, cancellationToken: ct)
            .ConfigureAwait(false);

        return new ImportedWorkItemResult
        {
            TargetWorkItemId = created.Id ?? throw new InvalidOperationException("Created work item has no ID."),
            IsNewlyCreated = true,
            CreatedAttachments = stored
        };
    }

    /// <inheritdoc/>
    public async Task ApplyRevisionAsync(
        int targetWorkItemId,
        IReadOnlyList<PlatformWorkItemField> fields,
        IReadOnlyList<RelatedWorkItemLink> relatedLinks,
        IReadOnlyList<ExternalWorkItemLink> externalLinks,
        IReadOnlyList<HyperlinkWorkItemLink> hyperlinks,
        IReadOnlyList<AttachmentUploadResult> attachmentResults,
        WorkItemRelations removedLinks,
        CancellationToken ct)
    {
        ThrowIfDisposed();

        // One read of the target item gives both its relations (to skip links it already has)
        // and its set fields (so a field the source cleared is cleared here too).
        var current = await _witClient
            .GetWorkItemAsync(targetWorkItemId, expand: WorkItemExpand.Relations, cancellationToken: ct)
            .ConfigureAwait(false);
        var setOnTarget = new HashSet<string>(current.Fields?.Keys ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        var patch = BuildFieldPatch(fields, Operation.Add, fieldsSetOnTarget: setOnTarget);
        // ADR 0037: remove the links the source dropped in the same patch, before the adds.
        var kept = AddRemoveOperations(patch, current.Relations, removedLinks);
        AddRelationOperations(patch, relatedLinks, externalLinks, hyperlinks, attachmentResults, ReadRelations(new WorkItem { Relations = kept }));

        await _witClient
            .UpdateWorkItemAsync(patch, targetWorkItemId, bypassRules: true, cancellationToken: ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Adds a <c>remove</c> operation for each relation on the item that <paramref name="removedLinks"/>
    /// names, highest index first so the earlier indexes stay valid, and returns the relations kept.
    /// </summary>
    private static IList<WorkItemRelation> AddRemoveOperations(
        JsonPatchDocument patch,
        IList<WorkItemRelation>? relations,
        WorkItemRelations removedLinks)
    {
        relations ??= new List<WorkItemRelation>();
        var removeAt = new List<int>();
        for (var i = 0; i < relations.Count; i++)
        {
            if (IsRemoved(relations[i], removedLinks))
                removeAt.Add(i);
        }

        for (var n = removeAt.Count - 1; n >= 0; n--)
        {
            patch.Add(new JsonPatchOperation { Operation = Operation.Remove, Path = $"/relations/{removeAt[n]}" });
        }

        return relations.Where((_, i) => !removeAt.Contains(i)).ToList();
    }

    private static bool IsRemoved(WorkItemRelation relation, WorkItemRelations removedLinks)
    {
        var url = relation.Url ?? string.Empty;
        if (string.Equals(relation.Rel, "Hyperlink", StringComparison.OrdinalIgnoreCase))
            return removedLinks.Hyperlinks.Any(h => string.Equals(h.Location, url, StringComparison.OrdinalIgnoreCase));
        if (string.Equals(relation.Rel, "ArtifactLink", StringComparison.OrdinalIgnoreCase))
            return removedLinks.ExternalLinks.Any(e => string.Equals(e.LinkedArtifactUri, url, StringComparison.OrdinalIgnoreCase));
        if (!int.TryParse(url.Split('/').LastOrDefault(), out var relatedId))
            return false;
        return removedLinks.RelatedLinks.Any(r =>
            r.RelatedWorkItemId == relatedId && string.Equals(r.ArtifactLinkType, relation.Rel, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Adds a relation operation for each link and attachment, skipping any already present on
    /// <paramref name="existing"/> (null for a work item being created).
    /// </summary>
    private void AddRelationOperations(
        JsonPatchDocument patch,
        IReadOnlyList<RelatedWorkItemLink> relatedLinks,
        IReadOnlyList<ExternalWorkItemLink> externalLinks,
        IReadOnlyList<HyperlinkWorkItemLink> hyperlinks,
        IReadOnlyList<AttachmentUploadResult> attachmentResults,
        WorkItemRelations? existing)
    {
        var existingRelatedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existingExternalUris = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existingHyperlinkUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existingAttachmentUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (existing is not null)
        {
            foreach (var r in existing.RelatedLinks)
                existingRelatedIds.Add(r.RelatedWorkItemId.ToString());
            foreach (var e in existing.ExternalLinks)
                existingExternalUris.Add(e.LinkedArtifactUri ?? string.Empty);
            foreach (var h in existing.Hyperlinks)
                existingHyperlinkUrls.Add(h.Location ?? string.Empty);
        }

        foreach (var rel in relatedLinks)
        {
            if (existingRelatedIds.Contains(rel.RelatedWorkItemId.ToString())) continue;
            patch.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/relations/-",
                Value = new
                {
                    rel = rel.ArtifactLinkType,
                    url = RelatedWorkItemUrl(OrganisationUrl, rel.RelatedWorkItemId),
                    attributes = rel.Comment is not null ? new { comment = rel.Comment } : null
                }
            });
        }

        foreach (var ext in externalLinks)
        {
            if (string.IsNullOrEmpty(ext.LinkedArtifactUri) || existingExternalUris.Contains(ext.LinkedArtifactUri)) continue;
            patch.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/relations/-",
                Value = new
                {
                    rel = ext.ArtifactLinkType,
                    url = ext.LinkedArtifactUri,
                    attributes = ext.Comment is not null ? new { comment = ext.Comment } : null
                }
            });
        }

        foreach (var hyper in hyperlinks)
        {
            if (string.IsNullOrEmpty(hyper.Location) || existingHyperlinkUrls.Contains(hyper.Location)) continue;
            patch.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/relations/-",
                Value = new
                {
                    rel = "Hyperlink",
                    url = hyper.Location,
                    attributes = hyper.Comment is not null ? new { comment = hyper.Comment } : null
                }
            });
        }

        foreach (var att in attachmentResults)
        {
            if (string.IsNullOrEmpty(att.AttachmentUrl) || existingAttachmentUrls.Contains(att.AttachmentUrl)) continue;
            patch.Add(new JsonPatchOperation
            {
                Operation = Operation.Add,
                Path = "/relations/-",
                Value = new
                {
                    rel = "AttachedFile",
                    url = att.AttachmentUrl,
                    attributes = new { name = att.FileName }
                }
            });
        }
    }

    /// <inheritdoc/>
    public async Task<string> UploadEmbeddedImageAsync(
        string fileName,
        Stream content,
        CancellationToken ct)
    {
        ThrowIfDisposed();

        var attachment = await _witClient
            .CreateAttachmentAsync(content, fileName: fileName, cancellationToken: ct)
            .ConfigureAwait(false);

        return attachment.Url
            ?? throw new InvalidOperationException($"Embedded image upload for {fileName} returned no URL.");
    }

    /// <inheritdoc/>
    public async Task CreateCommentAsync(
        int targetWorkItemId,
        string text,
        CancellationToken ct)
    {
        ThrowIfDisposed();

        await _witClient
            .AddCommentAsync(
                new CommentCreate { Text = text },
                _project,
                targetWorkItemId,
                cancellationToken: ct)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<WorkItemRelations> GetExistingRelationsAsync(
        int targetWorkItemId,
        CancellationToken ct)
    {
        ThrowIfDisposed();

        var workItem = await _witClient
            .GetWorkItemAsync(targetWorkItemId, expand: WorkItemExpand.Relations, cancellationToken: ct)
            .ConfigureAwait(false);
        return ReadRelations(workItem);
    }

    private static WorkItemRelations ReadRelations(WorkItem workItem)
    {
        var relations = workItem.Relations ?? new List<WorkItemRelation>();

        var related = new List<RelatedWorkItemLink>();
        var external = new List<ExternalWorkItemLink>();
        var hyperlinks = new List<HyperlinkWorkItemLink>();

        foreach (var r in relations)
        {
            if (string.Equals(r.Rel, "Hyperlink", StringComparison.OrdinalIgnoreCase))
            {
                hyperlinks.Add(new HyperlinkWorkItemLink
                {
                    ArtifactLinkType = r.Rel ?? string.Empty,
                    Location = r.Url ?? string.Empty
                });
            }
            else if (string.Equals(r.Rel, "ArtifactLink", StringComparison.OrdinalIgnoreCase))
            {
                external.Add(new ExternalWorkItemLink
                {
                    ArtifactLinkType = r.Rel ?? string.Empty,
                    LinkedArtifactUri = r.Url ?? string.Empty
                });
            }
            else if (r.Url is not null && int.TryParse(r.Url.Split('/').LastOrDefault(), out var relatedId))
            {
                related.Add(new RelatedWorkItemLink
                {
                    ArtifactLinkType = r.Rel ?? string.Empty,
                    RelatedWorkItemId = relatedId
                });
            }
        }

        return new WorkItemRelations
        {
            RelatedLinks = related,
            ExternalLinks = external,
            Hyperlinks = hyperlinks
        };
    }

    /// <inheritdoc/>
    public async Task<bool> WorkItemTypeExistsAsync(string workItemType, CancellationToken ct)
    {
        ThrowIfDisposed();

        if (string.IsNullOrWhiteSpace(workItemType))
        {
            return false;
        }

        var cachedWorkItemTypes = _cachedWorkItemTypes;
        if (cachedWorkItemTypes is null)
        {
            await _workItemTypeCacheLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                cachedWorkItemTypes = _cachedWorkItemTypes;
                if (cachedWorkItemTypes is null)
                {
                    var types = await _witClient.GetWorkItemTypesAsync(_project, cancellationToken: ct).ConfigureAwait(false);
                    cachedWorkItemTypes = new HashSet<string>(
                        types
                            .Select(t => t.Name)
                            .Where(name => !string.IsNullOrWhiteSpace(name))
                            .Select(name => name!),
                        StringComparer.OrdinalIgnoreCase);
                    _cachedWorkItemTypes = cachedWorkItemTypes;
                }
            }
            finally
            {
                _workItemTypeCacheLock.Release();
            }
        }

        return cachedWorkItemTypes.Contains(workItemType.Trim());
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    /// <inheritdoc/>
    public async Task<bool> WorkItemExistsAsync(int targetWorkItemId, CancellationToken ct)
    {
        ThrowIfDisposed();

        try
        {
            var wi = await _witClient
                .GetWorkItemAsync(targetWorkItemId, cancellationToken: ct)
                .ConfigureAwait(false);
            return wi is not null;
        }
        catch (Microsoft.VisualStudio.Services.Common.VssServiceException ex)
            when (ex.Message.Contains("does not exist", StringComparison.OrdinalIgnoreCase)
               || ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
    }

    // --- Helpers ---

    internal static JsonPatchDocument BuildFieldPatch(
        IReadOnlyList<PlatformWorkItemField> fields,
        Operation op,
        IReadOnlySet<string>? additionalExcludedFieldReferences = null,
        ISet<string>? fieldsSetOnTarget = null)
    {
        var doc = new JsonPatchDocument();
        foreach (var field in fields)
        {
            if (string.IsNullOrWhiteSpace(field.ReferenceName)) continue;
            if (s_nonWritableFieldReferences.Contains(field.ReferenceName)) continue;
            if (additionalExcludedFieldReferences?.Contains(field.ReferenceName) == true) continue;
            if (field.Value is null)
            {
                // Azure DevOps rejects a null add (#169). On an update, a null the target has a
                // value for means the source cleared the field, so the target clears it too.
                if (fieldsSetOnTarget?.Contains(field.ReferenceName) == true)
                    doc.Add(new JsonPatchOperation { Operation = Operation.Remove, Path = $"/fields/{field.ReferenceName}" });
                continue;
            }
            doc.Add(new JsonPatchOperation
            {
                Operation = op,
                Path = $"/fields/{field.ReferenceName}",
                Value = field.Value
            });
        }
        return doc;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
