// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Bos;

/// <summary>What becomes of a swap to a leveled list.</summary>
internal enum BosLeveled
{
    /// <summary>The list itself is placed.</summary>
    Placed,

    /// <summary>What it gives at the reference's level is placed, or the list itself in an encounter zone.</summary>
    WorkedOutUnlessZoned,

    /// <summary>What it gives at the reference's level is placed; an encounter zone cancels the swap.</summary>
    CancelledWhenZoned,
}

/// <summary>What of BOS differs between its releases, as docs/rule-syntax/bos.md lists it.</summary>
internal abstract class BosVersion
{
    private static readonly char[] Comma = [','];

    /// <summary>The installed release's; the nearest one's without its rolls where the release is not one modelled, or none is installed.</summary>
    public static BosVersion Of(IModlistContext modlist)
    {
        var seeds = new BosSeeds(modlist);
        if (modlist.Release.ToCategory() == GameCategory.Fallout4)
        {
            var fallout4 = modlist.FileVersion($"F4SE/Plugins/{BosFramework.Fallout4Dll}");
            return fallout4?.Major == 1 ? new BosFallout4First(seeds) : new BosFallout4Second(seeds, rolls: fallout4?.Major == 2);
        }
        var skyrim = modlist.FileVersion($"SKSE/Plugins/{BosFramework.SkyrimDll}");
        return skyrim?.Major >= 4 ? new BosSkyrimFourth(seeds, rolls: skyrim.Major == 4) : new BosSkyrimThird(seeds, skyrim);
    }

    /// <summary>What tells its reading of a file apart from another release's.</summary>
    public abstract string Name { get; }

    /// <summary>The folder it reads configs directly in, relative to the data folder and ending in a slash; empty for the data folder.</summary>
    public virtual string Folder => "";

    /// <summary>The record types it has conditions for.</summary>
    public abstract IReadOnlyList<string> ConditionTypes { get; }

    public abstract BosPropertyRules PropertyRules { get; }

    public abstract BosLeveled Leveled { get; }

    /// <summary>Whether a swap line's key may be a comma list.</summary>
    public virtual bool ListsKeys => false;

    /// <summary>Whether only the first group whose conditions hold is tried.</summary>
    public virtual bool FirstGroupOnly => false;

    /// <summary>What an unconditional section's lines do.</summary>
    public virtual BosKind KindOf(string section) => section switch
    {
        "Forms" => BosKind.Forms,
        "Transforms" or "Properties" => BosKind.Transforms,
        _ => BosKind.References,
    };

    /// <summary>A chance field as it reads it; null for one it cannot read, which throws.</summary>
    public abstract BosChance? Chance(string? field);

    /// <summary>A conditional section's conditions, looked up.</summary>
    public virtual BosFilter Filter(string conditions, IModlistContext modlist) =>
        new([], [.. conditions.Split(Comma).Select(c => c is ['-', .. var rest] ? BosCondition.Of(rest, true, modlist, ConditionTypes) : BosCondition.Of(c, false, modlist, ConditionTypes))]);

    /// <summary>Lines of one key in the order tried.</summary>
    /// <param name="loaded">The lines in load order.</param>
    public virtual IReadOnlyList<BosEntry> Tried(IReadOnlyList<BosEntry> loaded) => [.. Enumerable.Reverse(loaded)];

    /// <summary>Conditional lines of one key as the groups tried, in the order tried.</summary>
    /// <param name="loaded">The lines in load order.</param>
    /// <param name="filter">Gives conditions as written, looked up.</param>
    public abstract IReadOnlyList<BosGroup> Groups(IReadOnlyList<BosEntry> loaded, Func<string, BosFilter> filter);

    /// <summary>A swap line's several targets in the order it draws from them; null when that cannot be told.</summary>
    public abstract IReadOnlyList<FormKey>? Drawn(IReadOnlyList<FormKey> written, IModlistContext modlist);

    /// <summary>Whether it rolls the chance the same each time for a reference, in a way modelled.</summary>
    public abstract bool Repeats(BosChance chance);

    /// <summary>Whether a drawn number passes a chance.</summary>
    public virtual bool Passes(BosChance chance, BosDice dice) => dice.Real(0, 100) <= (float)chance.Percent;

    /// <summary>What an entry's chance and its pick from several targets are rolled with for a reference; null when that cannot be told.</summary>
    public abstract BosDice? Roll(BosEntry entry, IRecordContext reference);

    /// <summary>What an entry's values are drawn from their ranges with.</summary>
    public abstract BosDice? Values(BosEntry entry, IRecordContext reference);

    /// <summary>Forms by their IDs in game, as a line with several keys goes through them; null when that cannot be told.</summary>
    public virtual IReadOnlyList<FormKey>? Sorted(IReadOnlyList<FormKey> forms) => null;

    /// <summary>What a line with several keys draws each its target with, once when the game loads.</summary>
    public virtual BosDice? Assignment(BosLine line) => null;
}
