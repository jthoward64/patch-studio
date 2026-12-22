// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>An NPC stat a runtime framework rolls anew for each actor.</summary>
public enum NpcStat
{
    /// <summary>The actor's scale.</summary>
    Scale,

    /// <summary>Health.</summary>
    Health,

    /// <summary>Ranged damage.</summary>
    RangedDamage,

    /// <summary>Speed multiplier.</summary>
    SpeedMult,

    /// <summary>Unarmed damage.</summary>
    UnarmedDamage,

    /// <summary>Damage resistance.</summary>
    DamageResist,

    /// <summary>Electrical resistance.</summary>
    ElectricResist,

    /// <summary>Energy resistance.</summary>
    EnergyResist,

    /// <summary>Fire resistance.</summary>
    FireResist,

    /// <summary>Frost resistance.</summary>
    FrostResist,

    /// <summary>Poison resistance.</summary>
    PoisonResist,

    /// <summary>Radiation resistance.</summary>
    RadResist,
}

/// <summary>The range a stat is rolled from for each actor: around <see cref="Min"/> plus <see cref="Bias"/> of the way to <see cref="Max"/>, held
/// within the two, then multiplied by <see cref="Mult"/>.</summary>
/// <param name="Min">The lowest value rolled.</param>
/// <param name="Max">The highest value rolled.</param>
/// <param name="Bias">Where the values gather, from 0 at <paramref name="Min"/> to 1 at <paramref name="Max"/>.</param>
/// <param name="Mult">What the rolled value is multiplied by.</param>
/// <param name="Enabled">Whether the stat is rolled at all; when not, the actor keeps the value the game gives it.</param>
public sealed record StatRange(double Min, double Max, double Bias = 0.5, double Mult = 1, bool Enabled = true);

/// <summary>Rolls an NPC's stat for each actor from a range, which <see cref="IRecordContext.StatRanges"/> reads.</summary>
/// <param name="Stat">The stat.</param>
/// <param name="Range">The range.</param>
public sealed record SetStatRange(NpcStat Stat, StatRange Range) : Change;
