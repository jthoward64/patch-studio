// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>An Edit on one of a tab's records, the project's own or one a framework makes in game, or a group of the same Edit on several.</summary>
/// <param name="Record">The record's name or editor ID; for a group, how many there are.</param>
/// <param name="Change">What it changes, such as <c>Weight</c>.</param>
/// <param name="Value">The value it gives.</param>
/// <param name="From">The project, the Trait that made it, or the framework.</param>
/// <param name="Mod">The project's layer holding it, or the mod installing a framework's line; empty for neither.</param>
/// <param name="File">The line as <c>path:line</c> of a framework's rule, or of the installed rule that suggested the Trait; empty otherwise.</param>
/// <param name="Made">The Edit as the project or a framework makes it; for a group, its first record's.</param>
/// <param name="Kind">The record's kind; for a group, its first's.</param>
/// <param name="Summary">The record; for a group, its first.</param>
internal sealed record EditRowViewModel(string Record, string Change, string Value, string From, string Mod, string File, AppliedEdit Made, RecordKind Kind, RecordSummary Summary)
{
    /// <summary>Why the Recipe suggestion applying the Trait that made it was made, by the installed rule that decided it; null for none.</summary>
    public string? Reason { get; init; }

    /// <summary>Tells the Edit from others, and stays the same when it is given another value.</summary>
    public EditKey Key { get; init; } = EditKey.Of(Made);

    /// <summary>The same Edit on each record of a group; empty for one Edit.</summary>
    public IReadOnlyList<EditRowViewModel> Members { get; init; } = [];

    public bool IsGroup => Members.Count > 0;

    /// <summary>Whether a group's records are listed under it.</summary>
    public bool IsOpen { get; init; }

    /// <summary>The group's own text in the Record column, for a record listed under one; null otherwise.</summary>
    public string? Under { get; init; }

    public bool IsMember => Under is not null;

    /// <summary>What the Record column sorts by, which keeps a group's records under it.</summary>
    public string SortRecord => Under ?? Record;

    /// <summary>The Edits the row stands for: a group's, or itself.</summary>
    public IReadOnlyList<EditRowViewModel> Edits => IsGroup ? Members : [this];

    /// <summary>Whether it was made by hand in the active rules layer, so can be changed or taken back here.</summary>
    public bool IsManual { get; init; }

    /// <summary>Why it cannot be changed here though made by hand, naming the layer to make active; null otherwise.</summary>
    public string? Locked { get; init; }

    /// <summary>What the row's tooltip says: the reason a suggestion was made, or why it cannot be changed here.</summary>
    public string? Tip => Reason ?? Locked;

    /// <summary>The qualified name of the Trait that made it; null for one made otherwise.</summary>
    public string? Trait => Made.Origin.Own() is { Trait: { } trait } ? trait : null;

    /// <summary>Whether its value is typed in place.</summary>
    public bool IsTyped => IsManual && InlineEdits.Typed(Made.Edit.Change);

    /// <summary>Whether it is flipped in place.</summary>
    public bool IsFlipped => IsManual && InlineEdits.Flipped(Made.Edit.Change);
}
