// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records;

/// <param name="ByRecord">Each record's races.</param>
/// <param name="Races">Each of those races the modlist has, by its FormKey.</param>
public sealed record RaceSupport(IReadOnlyDictionary<FormKey, IReadOnlySet<FormKey>> ByRecord, IReadOnlyDictionary<FormKey, RecordSummary> Races);

/// <summary>The races armors are built for, through the armor addons that draw them.</summary>
public static class ArmorRaces
{
    private static readonly IReadOnlySet<FormKey> NoRaces = new HashSet<FormKey>();

    /// <summary>Whether records with this Mutagen getter interface are built for races through armor addons.</summary>
    public static bool On(Type getter) =>
        getter == typeof(Skyrim.IArmorGetter) || getter == typeof(Skyrim.IArmorAddonGetter)
        || getter == typeof(Fallout4.IArmorGetter) || getter == typeof(Fallout4.IArmorAddonGetter);

    /// <summary>An armor's races are those of its addons; an addon's are its own.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="kind">The records' type.</param>
    /// <param name="summaries">The records.</param>
    public static RaceSupport Of(RecordResolver records, RecordKind kind, IEnumerable<RecordSummary> summaries)
    {
        var reader = RecordReaders.For(records.Data.Source.Release);
        var addonKind = records.Kind("ArmorAddon");
        var read = records.Records(kind, summaries);
        Dictionary<FormKey, IReadOnlySet<FormKey>> byRecord;
        if (kind == addonKind)
        {
            byRecord = read.ToDictionary(r => r.Key, r => reader.Races(r.Value));
        }
        else
        {
            var addons = read.ToDictionary(r => r.Key, r => reader.Addons(r.Value));
            var catalog = records.Catalog(addonKind);
            var addonRaces = records.Records(addonKind, addons.Values.SelectMany(a => a).Distinct().Select(catalog.Find).OfType<RecordSummary>())
                .ToDictionary(a => a.Key, a => reader.Races(a.Value));
            byRecord = addons.ToDictionary(a => a.Key, a => (IReadOnlySet<FormKey>)a.Value.SelectMany(addon => addonRaces.GetValueOrDefault(addon, NoRaces)).ToHashSet());
        }
        var raceCatalog = records.Catalog(records.Kind("Race"));
        var races = byRecord.Values.SelectMany(r => r).Distinct().Select(raceCatalog.Find).OfType<RecordSummary>().ToDictionary(r => r.FormKey);
        return new RaceSupport(byRecord, races);
    }
}
