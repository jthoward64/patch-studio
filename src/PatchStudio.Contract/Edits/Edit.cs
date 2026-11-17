// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>A change to one record, independent of how a writer expresses it.</summary>
public closed record Edit
{
    /// <summary>The record changed.</summary>
    public abstract FormKey Target { get; init; }
}
