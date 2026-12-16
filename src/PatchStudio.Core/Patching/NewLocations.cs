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
    /// <param name="project">The project as it stands, whose free IDs it takes from.</param>
    /// <param name="release">The project's game.</param>
    /// <param name="editorId">Its editor ID.</param>
    /// <param name="name">Its name; null for none.</param>
    /// <param name="links">What it links to, such as its parent location.</param>
    /// <param name="cells">The cells to put in it, in place of their manual location.</param>
    /// <param name="hand">The project's Edits, and those of the layer a step goes into.</param>
    /// <param name="writers">The installed writers; a cell none can express its new location on keeps its old one.</param>
    public static ManualEditStep Plan(
        Project project, Mutagen.Bethesda.GameRelease release, string editorId, string? name, IReadOnlyDictionary<RecordLink, FormKey> links, IReadOnlyList<IRecordContext> cells,
        HandEdits hand, IReadOnlyList<IWriter> writers)
    {
        var (location, created) = NewRecords.Plan(project, release, RecordLinks.Takes(RecordLink.Location)!, editorId, name, links);
        var assign = ManualEdits.SetLink(cells, hand, RecordLink.Location, location, writers);
        return new ManualEditStep([.. created, .. assign.Actions], assign.Skipped);
    }
}
