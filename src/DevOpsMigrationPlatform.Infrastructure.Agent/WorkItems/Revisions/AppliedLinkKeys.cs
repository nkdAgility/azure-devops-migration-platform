// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.Linq;
using DevOpsMigrationPlatform.Abstractions.Agent.WorkItems;

namespace DevOpsMigrationPlatform.Infrastructure.Agent.WorkItems.Revisions;

/// <summary>
/// The keys that name the links import applied to a target item (ADR 0037):
/// <c>R|&lt;link type&gt;|&lt;target id&gt;</c>, <c>E|&lt;link type&gt;|&lt;uri&gt;</c> and <c>H|&lt;url&gt;</c>.
/// </summary>
internal static class AppliedLinkKeys
{
    public static IReadOnlyCollection<string> For(
        IEnumerable<RelatedWorkItemLink> related,
        IEnumerable<ExternalWorkItemLink> external,
        IEnumerable<HyperlinkWorkItemLink> hyperlinks)
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in related)
            if (!string.IsNullOrWhiteSpace(r.ArtifactLinkType)) keys.Add($"R|{r.ArtifactLinkType}|{r.RelatedWorkItemId}");
        foreach (var e in external)
            if (!string.IsNullOrWhiteSpace(e.LinkedArtifactUri)) keys.Add($"E|{e.ArtifactLinkType}|{e.LinkedArtifactUri}");
        foreach (var h in hyperlinks)
            if (!string.IsNullOrWhiteSpace(h.Location)) keys.Add($"H|{h.Location}");
        return keys;
    }

    public static WorkItemRelations ToRelations(IEnumerable<string> keys)
    {
        var related = new List<RelatedWorkItemLink>();
        var external = new List<ExternalWorkItemLink>();
        var hyperlinks = new List<HyperlinkWorkItemLink>();
        foreach (var key in keys)
        {
            if (key.StartsWith("H|", StringComparison.Ordinal))
            {
                hyperlinks.Add(new HyperlinkWorkItemLink { ArtifactLinkType = "Hyperlink", Location = key.Substring(2) });
                continue;
            }

            // R and E keys: kind|type|value; the value may itself hold '|'.
            var parts = key.Split(new[] { '|' }, 3);
            if (parts.Length != 3) continue;
            if (parts[0] == "R" && int.TryParse(parts[2], out var targetId))
                related.Add(new RelatedWorkItemLink { ArtifactLinkType = parts[1], RelatedWorkItemId = targetId });
            else if (parts[0] == "E")
                external.Add(new ExternalWorkItemLink { ArtifactLinkType = parts[1], LinkedArtifactUri = parts[2] });
        }

        return new WorkItemRelations { RelatedLinks = related, ExternalLinks = external, Hyperlinks = hyperlinks };
    }
}
