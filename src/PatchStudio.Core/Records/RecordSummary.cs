// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <summary>A record as the load order leaves it.</summary>
/// <param name="FormKey">The record; its plugin is the one that created it.</param>
/// <param name="EditorId">The record's editor ID, when it has one.</param>
/// <param name="Name">Its in-game name, in the game's language, when its type has one.</param>
/// <param name="Overrides">Every plugin with the record, in load order; the last one wins.</param>
/// <param name="Type">An armor's or weapon's type, such as heavy armor or a bow.</param>
public sealed record RecordSummary(FormKey FormKey, string? EditorId, string? Name, IReadOnlyList<ModKey> Overrides, string? Type = null)
{
    /// <summary>The last plugin in the load order to change it.</summary>
    public ModKey Plugin => Overrides[^1];

    public ModKey Origin => FormKey.ModKey;
}
