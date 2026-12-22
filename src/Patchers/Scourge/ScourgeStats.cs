// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Scourge;

/// <summary>The stats SCOURGE rolls, in the order of its plugin's records, with the names its files and Globals use.</summary>
internal static class ScourgeStats
{
    public static IReadOnlyList<NpcStat> All { get; } = Enum.GetValues<NpcStat>();

    /// <summary>The stat's name in YAML <c>ActorValues</c> and in Global editor IDs.</summary>
    public static string Name(NpcStat stat) => stat == NpcStat.RangedDamage ? "RangedDmg" : stat.ToString();

    public static NpcStat? Named(string name) => All.Cast<NpcStat?>().FirstOrDefault(s => Name(s!.Value) == name);

    /// <summary>The keyword in <c>SCOURGE.esp</c> that keeps an actor's stat as the game gives it.</summary>
    public static FormKey Exclusion(NpcStat stat) => new(ScourgeFramework.Plugin, 0x101u + (uint)stat);

    /// <summary>The Global in <c>SCOURGE.esp</c> every rolled value of the stat is multiplied by.</summary>
    public static FormKey GlobalMult(NpcStat stat) => new(ScourgeFramework.Plugin, 0x4u + (uint)stat);
}
