// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

public static class NewRecords
{
    /// <summary>The actions creating a record of the project's own, named and linked as given.</summary>
    /// <param name="project">The project as it stands, whose free IDs it takes from.</param>
    /// <param name="release">The project's game.</param>
    /// <param name="recordType">Its type's name, such as <c>Outfit</c>.</param>
    /// <param name="editorId">Its editor ID.</param>
    /// <param name="name">Its name; null for none.</param>
    /// <param name="links">What it links to.</param>
    /// <returns>Its FormKey and the actions.</returns>
    public static (FormKey Record, IReadOnlyList<ProjectAction> Actions) Plan(
        Project project, GameRelease release, string recordType, string editorId, string? name, IReadOnlyDictionary<RecordLink, FormKey> links)
    {
        var record = StableAllocator.For(project, release).GetNextFormKey(editorId);
        return (record,
        [
            new CreateRecord(recordType, record, editorId),
            .. name is null ? [] : new[] { new AddRule(new Edit(record, new SetName(name))) },
            .. links.Select(l => new AddRule(new Edit(record, new SetLink(l.Key, l.Value)))),
        ]);
    }
}
