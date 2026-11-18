// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The records a link can be set to.</summary>
internal static class LinkTargets
{
    /// <summary>The records of the type the link takes; for a link taking any type, those of the types the records link to now.</summary>
    public static IReadOnlyList<RecordSummary> Of(ProjectSession session, RecordLink link, IReadOnlyList<Contract.IRecordContext> records) =>
        RecordLinks.Takes(link) is { } type
            ? session.Catalog(session.Records.Kind(type)).Records
            : [.. session.Records.Resolve([.. records.Select(r => r.Link(link)).OfType<Mutagen.Bethesda.Plugins.FormKey>().Distinct()], []).Values.Select(r => r.Kind).Distinct().SelectMany(k => session.Catalog(k).Records)];
}
