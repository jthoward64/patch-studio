// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>An NPC's level as frameworks write the game's one 16-bit number for it: a fixed level, or thousandths of the player's.</summary>
public static class NpcLevels
{
    /// <summary>The NPC's level follows the player's.</summary>
    public static readonly RuleFilter FollowsPlayer = new InRange(RecordField.LevelMult, null, null);

    /// <summary>A number cast into the 16-bit field, held to what reads back as the same number; null for one outside that.</summary>
    public static short? Raw(double? value) => value is { } given && Math.Truncate(given) is >= 0 and <= short.MaxValue and var whole ? (short)whole : null;

    /// <summary>The steps setting the raw number, each read as the NPC stands.</summary>
    public static IEnumerable<(RuleFilter? Condition, IEnumerable<Change> Changes)> SetRaw(short raw) =>
    [
        (FollowsPlayer, [new SetField(RecordField.LevelMult, raw / 1000f)]),
        (new Negated(FollowsPlayer), [new SetField(RecordField.Level, raw)]),
    ];
}
