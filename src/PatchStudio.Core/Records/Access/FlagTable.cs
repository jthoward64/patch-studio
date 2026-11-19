// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records.Access;

/// <summary>A game's flags that are on or off.</summary>
internal sealed class FlagTable : AccessTable<RecordFlagKind, bool?, bool>
{
    /// <summary>Whether a placed reference starts disabled.</summary>
    public static bool? StartsDisabled(IMajorRecordGetter placed) => (placed.MajorRecordFlagsRaw & PlacedFlags.InitiallyDisabled) != 0;

    public static void StartDisabled(IMajorRecord placed, bool on) =>
        placed.MajorRecordFlagsRaw = on ? placed.MajorRecordFlagsRaw | PlacedFlags.InitiallyDisabled : placed.MajorRecordFlagsRaw & ~PlacedFlags.InitiallyDisabled;
}
