// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>What the selected records hold in each field the user can set by hand, as the distinct values across them.</summary>
/// <param name="HasManualEdits">Whether any of them has an Edit made by hand.</param>
/// <param name="Nameable">Whether an installed writer can name any of them.</param>
/// <param name="Names">Their names, without tags; null for a record without one.</param>
/// <param name="Prefixes">The tag their manual Edits put before the name; null where they put none.</param>
/// <param name="Suffixes">The tag their manual Edits put after the name; null where they put none.</param>
/// <param name="Describable">Whether an installed writer can give any of them a description.</param>
/// <param name="Descriptions">Their descriptions; null for a record without one.</param>
/// <param name="Fields">Each field's values among the records that have it; a field none of them has is left out.</param>
/// <param name="Links">Each link's forms among the records that have it, null for empty; a link none of them has is left out.</param>
/// <param name="Flags">Each flag's states among the records that have it; a flag none of them has is left out.</param>
/// <param name="Slots">Every biped slot, with how many of the records that take biped slots hold it.</param>
/// <param name="SlotRecords">How many of the records take biped slots.</param>
/// <param name="AttachParentSlots">Each attach parent slot some of the records offer, with how many offer it.</param>
/// <param name="AttachSlotRecords">How many of the records offer attach parent slots.</param>
/// <param name="ObjectModProperties">Each Fallout 4 object mod property some of the records carry, with how many carry it.</param>
/// <param name="ObjectModRecords">How many of the records are object mods.</param>
/// <param name="ObjectModPropertyNames">The property names any of those mods takes.</param>
/// <param name="StatRanged">Whether an installed writer can give any of them a stat range.</param>
/// <param name="StatRanges">Each stat's ranges among the records, null for a record without one.</param>
public sealed record ManualState(
    bool HasManualEdits,
    bool Nameable,
    IReadOnlySet<string?> Names,
    IReadOnlySet<string?> Prefixes,
    IReadOnlySet<string?> Suffixes,
    bool Describable,
    IReadOnlySet<string?> Descriptions,
    IReadOnlyDictionary<RecordField, IReadOnlySet<double>> Fields,
    IReadOnlyDictionary<RecordLink, IReadOnlySet<FormKey?>> Links,
    IReadOnlyDictionary<RecordFlagKind, IReadOnlySet<bool>> Flags,
    IReadOnlyList<SlotHolding> Slots,
    int SlotRecords,
    IReadOnlyDictionary<FormKey, int> AttachParentSlots,
    int AttachSlotRecords,
    IReadOnlyDictionary<ObjectModProperty, int> ObjectModProperties,
    int ObjectModRecords,
    IReadOnlyList<string> ObjectModPropertyNames,
    bool StatRanged,
    IReadOnlyDictionary<NpcStat, IReadOnlySet<StatRange?>> StatRanges)
{
    public static ManualState None { get; } =
        new(false, false, new HashSet<string?>(), new HashSet<string?>(), new HashSet<string?>(), false, new HashSet<string?>(), new Dictionary<RecordField, IReadOnlySet<double>>(), new Dictionary<RecordLink, IReadOnlySet<FormKey?>>(),
            new Dictionary<RecordFlagKind, IReadOnlySet<bool>>(), [], 0, new Dictionary<FormKey, int>(), 0, new Dictionary<ObjectModProperty, int>(), 0, [], false,
            new Dictionary<NpcStat, IReadOnlySet<StatRange?>>());
}

/// <param name="Slot">The slot's number, 30 to 61.</param>
/// <param name="Game">The game, which decides what the slot is for.</param>
/// <param name="Holding">How many of the records hold it.</param>
public sealed record SlotHolding(int Slot, Mutagen.Bethesda.GameCategory Game, int Holding);
