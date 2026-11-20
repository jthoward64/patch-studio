// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

public static class NewRecords
{
    /// <summary>The actions creating a record of the project's own, named and linked as given.</summary>
    /// <param name="actions">The project's actions so far, which its FormKey follows.</param>
    /// <param name="recordType">Its type's name, such as <c>Outfit</c>.</param>
    /// <param name="editorId">Its editor ID.</param>
    /// <param name="name">Its name; null for none.</param>
    /// <param name="links">What it links to.</param>
    /// <returns>Its FormKey and the actions.</returns>
    public static (FormKey Record, IReadOnlyList<ProjectAction> Actions) Plan(
        IReadOnlyList<ProjectAction> actions, string recordType, string editorId, string? name, IReadOnlyDictionary<RecordLink, FormKey> links)
    {
        var record = ProjectRecords.Next(actions);
        return (record,
        [
            new CreateRecord(recordType, record, editorId),
            .. name is null ? [] : new[] { new AddRule(new Edit(record, new SetName(name))) },
            .. links.Select(l => new AddRule(new Edit(record, new SetLink(l.Key, l.Value)))),
        ]);
    }
}
