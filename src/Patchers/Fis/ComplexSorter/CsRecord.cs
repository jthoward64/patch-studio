// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins.Aspects;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A record of any type as Complex Sorter's rules read it.</summary>
/// <param name="context">The record as the project's Edits leave it, or the winning record for one a link names.</param>
/// <param name="signature">Its record signature, such as <c>ARMO</c>.</param>
/// <param name="links">Where the records its links name are found.</param>
internal sealed class CsRecord(IRecordContext context, string signature, CsLinks links)
{
    private const int ArmorResistance = 2;

    // Complex Sorter's _findLeveledItemRefRecord gives up after this many lists
    private const int ListDepth = 20;

    private static readonly CsPath KeywordList = CsPath.Of("KWDA");
    private static readonly CsPath ArmorRating = CsPath.Of("FNAM - FNAM\\Armor Rating");
    private static readonly CsPath Resistances = CsPath.Of("DAMA");
    private static readonly CsPath Race = CsPath.Of("RNAM - Race");
    private static readonly CsPath Addons = CsPath.Of("Models");
    private static readonly CsPath AdditionalRaces = CsPath.Of("Additional Races");
    private static readonly CsPath FirstEntry = CsPath.Of("Leveled List Entries\\Leveled List Entry\\LVLO\\Reference");
    private static readonly string[] HumanRaces = [" [RACE:00013746]", " [RACE:0011D83F]"];

    public IRecordContext Context => context;

    public string Signature => signature;

    public CsLinks Links => links;

    /// <summary>Its <c>FULL</c> name; null for a record without one, such as a leveled list, whose override name is another field.</summary>
    public string? FullName => context.Record is INamedGetter or INamedRequiredGetter ? context.Name : null;

    /// <summary>The base name of the plugin that defines it.</summary>
    public string Master => context.FormKey.ModKey.Name;

    /// <summary>The base name of the plugin whose version wins.</summary>
    public string Winner => context.Plugin.Name;

    /// <summary>The plugins whose own rule files apply, winner first.</summary>
    public IEnumerable<string> Sources => Winner == Master ? [Winner] : [Winner, Master];

    /// <summary>Its keywords' editor IDs, those Edits add that no plugin defines included.</summary>
    public IReadOnlySet<string> Keywords => field ??= (KeywordList.Resolve(this)?.EditorIds ?? [])
        .Concat(context is EffectiveContext effective ? effective.KeywordRefs.OfType<RuntimeKeyword>().Select(k => k.EditorId) : [])
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Its keywords as <c>plugin file:editor ID</c>, each by the plugin whose version of the keyword wins.</summary>
    public IReadOnlySet<string> KeywordsByFile => field ??= (KeywordList.Resolve(this)?.Items ?? [])
        .Select(k => k.Target is { } keyword ? $"{keyword.Context.Plugin.FileName}:{keyword.Context.EditorId}" : null).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>xEdit's name for it, as a link to it reads.</summary>
    public string ShortName => field ??= links.ShortName(this);

    /// <summary>Complex Sorter's <c>recordIsArmor</c>: an armor rating with <c>ObjectTypeArmor</c> or <c>ArmorTypeHat</c>, else resistances above 2.</summary>
    public bool IsArmor =>
        (Number(ArmorRating.Resolve(this)) > 0 && (Keywords.Contains("ObjectTypeArmor") || Keywords.Contains("ArmorTypeHat")))
        || (Resistances.Resolve(this)?.Items.Sum(r => Number(r.Child("Value"))) ?? 0) > ArmorResistance;

    /// <summary>Complex Sorter's <c>recordHasHumanRace</c>: its race, or a race of one of its armor addons, is one of the two game races it names by form ID.</summary>
    public bool HasHumanRace =>
        Human(Race.Resolve(this))
        || (Addons.Resolve(this)?.Items ?? []).Select(m => m.Child("MODL")?.Target).OfType<CsRecord>()
            .Any(a => Human(Race.Resolve(a)) || (AdditionalRaces.Resolve(a)?.Items ?? []).Any(r => Human(r)));

    /// <summary>The record a leveled list's first entry names, followed through leveled lists, as <c>SPECIAL:LeveledItemReference</c> reads; itself when it is no list.</summary>
    /// <returns>Null for a list without entries, or one naming what the load order lacks.</returns>
    public CsRecord? Listed()
    {
        var record = this;
        for (var depth = 0; depth <= ListDepth && record is not null; depth++)
        {
            if (record.Signature != "LVLI")
            {
                return record;
            }
            record = FirstEntry.Resolve(record)?.Target;
        }
        return null;
    }

    private static bool Human(CsElement? race) => race is { } element && HumanRaces.Any(r => element.Text.Contains(r, StringComparison.Ordinal));

    private static double Number(CsElement? element) =>
        element is { } e && double.TryParse(e.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : 0;
}
