// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A leveled list, container or NPC inventory two or more plugins override, whose entries merged over them differ from the winner's: what
/// lower plugins add comes back, and what tagged plugins take out goes, as Wrye Bash merges them.</summary>
/// <param name="Record">The record.</param>
/// <param name="RecordType">The record's type's name, such as <c>LeveledItem</c>.</param>
/// <param name="Winner">The plugin whose version the load order uses.</param>
/// <param name="Added">The forms the merge gives that the winner does not, each with the plugin giving it.</param>
/// <param name="Removed">The forms the winner gives that the merge does not, each with the plugin taking it out.</param>
public sealed record MergedList(FormKey Record, string RecordType, ModKey Winner, IReadOnlyList<MergedEntry> Added, IReadOnlyList<MergedEntry> Removed);
