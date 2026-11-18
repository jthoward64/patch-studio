// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

public static class NewLocations
{
    /// <summary>Creates a location of the project's own and puts cells in it, as one undo step.</summary>
    /// <param name="actions">The project's actions so far, which its FormKey follows.</param>
    /// <param name="editorId">Its editor ID.</param>
    /// <param name="name">Its name; null for none.</param>
    /// <param name="parent">Its parent location; null for none.</param>
    /// <param name="cells">The cells to put in it, in place of their manual location.</param>
    /// <param name="replay">The project's Edits.</param>
    /// <param name="writers">The installed writers; a cell none can express its new location on keeps its old one.</param>
    public static ManualEditStep Plan(
        IReadOnlyList<ProjectAction> actions, string editorId, string? name, FormKey? parent, IReadOnlyList<IRecordContext> cells, ReplayResult replay, IReadOnlyList<IWriter> writers)
    {
        var location = ProjectRecords.Next(actions);
        var assign = ManualEdits.SetLink(cells, replay, RecordLink.Location, location, writers);
        return new ManualEditStep(
        [
            new CreateRecord(RecordLinks.Takes(RecordLink.Location)!, location, editorId),
            .. name is null ? [] : new[] { new AddRule(new Edit(location, new SetName(name))) },
            .. parent is { } above ? [new AddRule(new Edit(location, new SetLink(RecordLink.ParentLocation, above)))] : Array.Empty<ProjectAction>(),
            .. assign.Actions,
        ], assign.Skipped);
    }
}
