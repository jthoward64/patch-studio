// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A field the winning override puts back to the base game's value, or leaves out, after a lower plugin changed it on purpose.</summary>
/// <param name="Field">Mutagen's name for the field, or for a flag the flag's, such as <c>Music</c> or <c>PublicArea</c>.</param>
/// <param name="Label">The host's words for the field.</param>
/// <param name="Setter">The last plugin below the winner that changed it.</param>
/// <param name="Tagged">Whether the setter carries Wrye Bash's tag for the field's group, or the game has no tag for it.</param>
/// <param name="Now">The winner's value: a FormKey for a link, null when empty, a list of such for a list, a bool for a flag.</param>
/// <param name="Restored">The value giving the change back, in the same form; for a list the winner's entries and those it lacks.</param>
public sealed record RegressedField(string Field, string Label, ModKey Setter, bool Tagged = true, object? Now = null, object? Restored = null);

/// <summary>A record whose winning override puts back fields lower plugins changed on purpose, the base game being its own plugins and the unofficial
/// patches built into it.</summary>
/// <param name="Record">The record.</param>
/// <param name="RecordType">The record's type's name, such as <c>Cell</c>.</param>
/// <param name="Winner">The plugin whose version the load order uses.</param>
/// <param name="Fields">The fields it puts back.</param>
public sealed record RegressedRecord(FormKey Record, string RecordType, ModKey Winner, IReadOnlyList<RegressedField> Fields);
