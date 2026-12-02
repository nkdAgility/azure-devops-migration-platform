// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using DevOpsMigrationPlatform.Abstractions.Agent.WorkItems.Revisions;
using DevOpsMigrationPlatform.Infrastructure.AzureDevOps.WorkItems.Revisions;

using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.VisualStudio.Services.WebApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevOpsMigrationPlatform.Infrastructure.AzureDevOps.Tests.WorkItems;

/// <summary>
/// REST export must write field values in a culture-independent form that the import can send back
/// to Azure DevOps: dates as ISO 8601, identities as their unique name (not the SDK type name).
/// Found by the #142 live harness: "18/11/2026 18:31:47" was rejected with TF401326.
/// </summary>
[TestClass]
[TestCategory("CodeTest")]
[TestCategory("UnitTests")]
public class AzureDevOpsRevisionValueFormatTests
{
    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Map_WritesDatesAsIso8601_WhateverTheMachineCulture()
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("en-GB");
        try
        {
            var raw = new RawWorkItemRevisionData
            {
                Id = 1,
                Rev = 1,
                Fields = new Dictionary<string, object?>
                {
                    ["System.CreatedDate"] = new DateTime(2026, 11, 18, 18, 31, 47, 543, DateTimeKind.Utc),
                    ["Microsoft.VSTS.Scheduling.StoryPoints"] = 2.5d,
                },
                Relations = [],
            };

            var revision = new AzureDevOpsWorkItemRevisionProcessor().Map(raw, previous: null);

            Assert.AreEqual("2026-11-18T18:31:47.5430000Z", Value(revision, "System.CreatedDate"));
            Assert.AreEqual("2.5", Value(revision, "Microsoft.VSTS.Scheduling.StoryPoints"));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void ToRaw_WritesIdentitiesAsUniqueName()
    {
        var wi = new WorkItem
        {
            Id = 1,
            Rev = 1,
            Fields = new Dictionary<string, object>
            {
                ["System.CreatedBy"] = new IdentityRef { DisplayName = "Martin Hinshelwood", UniqueName = "someone@example.com" },
            },
        };

        var raw = AzureDevOpsWorkItemRevisionSource.ToRaw(wi);

        Assert.AreEqual("someone@example.com", raw.Fields["System.CreatedBy"]);
    }

    [TestMethod]
    [TestCategory("CodeTest")]
    [TestCategory("UnitTests")]
    public void Map_WritesAClearedField_AsAnExplicitNullValue()
    {
        // Azure DevOps omits a cleared field from the next revision; without an explicit clear the
        // package (and the import filter) would keep the old value.
        var previous = new RawWorkItemRevisionData
        {
            Id = 1,
            Rev = 1,
            Fields = new Dictionary<string, object?> { ["System.AssignedTo"] = "someone@example.com", ["System.Title"] = "t" },
            Relations = [],
        };
        var current = new RawWorkItemRevisionData
        {
            Id = 1,
            Rev = 2,
            Fields = new Dictionary<string, object?> { ["System.Title"] = "t2" },
            Relations = [],
        };

        var revision = new AzureDevOpsWorkItemRevisionProcessor().Map(current, previous);

        var cleared = revision.Fields.Single(f => f.ReferenceName == "System.AssignedTo");
        Assert.IsNull(cleared.Value);
        Assert.AreEqual("t2", Value(revision, "System.Title"));
    }

    private static string? Value(DevOpsMigrationPlatform.Abstractions.Agent.WorkItems.WorkItemRevision revision, string field) =>
        revision.Fields.Single(f => f.ReferenceName == field).Value;
}
