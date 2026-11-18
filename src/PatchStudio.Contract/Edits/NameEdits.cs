// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Where a name tag goes.</summary>
public enum NameTagPosition
{
    /// <summary>Before the name.</summary>
    Prefix,

    /// <summary>After the name.</summary>
    Suffix,
}

/// <summary>Replaces the whole name.</summary>
/// <param name="Name">The new name.</param>
public sealed record SetName(string Name) : Change;

/// <summary>A tag composed with the effective name by the writer, such as <c>[Heavy]</c>.</summary>
/// <param name="Position">Before or after the name.</param>
/// <param name="Text">The tag, with any brackets it wants.</param>
public sealed record AddNameTag(NameTagPosition Position, string Text) : Change;
