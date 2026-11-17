// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>
/// The keywords each record type's winning records use, with the plugins those records come from, read once per type when first
/// asked; see <see cref="Contract.IModlistContext.KeywordsUsedOn"/>.
/// </summary>
public sealed class KeywordUsage(RecordResolver records)
{
    private readonly PluginReader _reader = new(records.Data);
    private readonly ConcurrentDictionary<string, Lazy<IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>?>> _byType = [with(StringComparer.Ordinal)];

    /// <param name="recordType">A record type's name, such as <c>Armor</c>; one the game lacks uses none.</param>
    /// <returns>Null when the type's records cannot be read.</returns>
    public IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? On(string recordType) =>
        _byType.GetOrAdd(recordType, type => new(() => Untrusted.Try(() => Read(type)))).Value;

    private Dictionary<FormKey, IReadOnlySet<ModKey>> Read(string recordType)
    {
        var used = new ConcurrentDictionary<FormKey, ConcurrentDictionary<ModKey, byte>>();
        void Use(IMajorRecordGetter record, IEnumerable<IFormLinkGetter>? keywords)
        {
            foreach (var keyword in keywords ?? [])
            {
                used.GetOrAdd(keyword.FormKey, _ => [])[record.FormKey.ModKey] = 0;
            }
        }
        if (Kind(recordType) is { } kind)
        {
            Each(kind, r => Use(r, (r as IKeywordedGetter)?.Keywords));
        }
        if (ObjectMods(recordType) is var (mods, modType))
        {
            Each(mods, r => Use(r, modType.IsInstanceOfType(r) ? ((IAObjectModificationGetter)r).TargetOmodKeywords : null));
        }
        return used.ToDictionary(p => p.Key, IReadOnlySet<ModKey> (p) => p.Value.Keys.ToHashSet());
    }

    // reads each winning record from its plugin, without copying it
    private void Each(RecordKind kind, Action<IMajorRecordGetter> read) =>
        Parallel.ForEach(records.Catalog(kind).Records.GroupBy(r => r.Plugin), group =>
        {
            var keys = group.Select(r => r.FormKey).ToHashSet();
            using var mod = _reader.Open(group.Key);
            foreach (var record in mod.EnumerateMajorRecords(kind.Getter).Where(r => keys.Contains(r.FormKey)))
            {
                read(record);
            }
        });

    // Fallout 4's object mods share one group, so each mod kind lists them all
    private (RecordKind Kind, Type Getter)? ObjectMods(string recordType) => recordType switch
    {
        "Armor" => Mods("ArmorModification", typeof(IArmorModificationGetter)),
        "Weapon" => Mods("WeaponModification", typeof(IWeaponModificationGetter)),
        _ => null,
    };

    private (RecordKind, Type)? Mods(string kind, Type getter) => Kind(kind) is { } found ? (found, getter) : null;

    private RecordKind? Kind(string name) => records.Kinds.FirstOrDefault(k => k.Name == name);
}
