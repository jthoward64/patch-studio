// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>A keyword a record carries, or carried until an Edit took it off.</summary>
/// <param name="Form">The keyword; null for one a runtime framework creates that no plugin defines.</param>
/// <param name="EditorId">Its editor ID; null when the load order does not name it.</param>
/// <param name="By">What put it there; null for the record's own plugin.</param>
/// <param name="RemovedBy">What took it off; null while the record carries it.</param>
public sealed record RecordKeyword(FormKey? Form, string? EditorId, EditOrigin? By = null, EditOrigin? RemovedBy = null)
{
    public bool Held => RemovedBy is null;

    /// <summary>Whether both name the same keyword, by form where both have one, else by editor ID.</summary>
    public bool Is(RecordKeyword other) =>
        Form is { } form && other.Form is { } otherForm ? form == otherForm : string.Equals(EditorId, other.EditorId, StringComparison.OrdinalIgnoreCase);
}
