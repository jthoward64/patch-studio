// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>Every record of one type in a load order, at the plugin that wins it.</summary>
public sealed class RecordCatalog
{
    // each record's own type, for a catalog of several
    private readonly IReadOnlyDictionary<FormKey, RecordKind>? _kinds;

    private RecordCatalog(RecordKind kind, IReadOnlyList<RecordSummary> records, IReadOnlyList<UnreadablePlugin> unreadable, IReadOnlyDictionary<FormKey, RecordKind>? kinds = null)
    {
        Kind = kind;
        _kinds = kinds;
        Records = records;
        Unreadable = unreadable;
        _byKey = new(() => records.ToDictionary(r => r.FormKey));
        _members = new(() => kinds is null ? [kind] : [.. kinds.Values.Distinct()]);
        _byPlugin = new(() => records.ToLookup(r => r.Plugin));
    }

    private readonly Lazy<Dictionary<FormKey, RecordSummary>> _byKey;
    private readonly Lazy<ILookup<ModKey, RecordSummary>> _byPlugin;
    private readonly Lazy<IReadOnlyList<RecordKind>> _members;

    /// <summary>The records a plugin wins.</summary>
    public IEnumerable<RecordSummary> WonBy(ModKey plugin) => _byPlugin.Value[plugin];

    /// <summary>The record with this FormKey, if the catalog has it.</summary>
    public RecordSummary? Find(FormKey key) => _byKey.Value.GetValueOrDefault(key);

    public RecordKind Kind { get; }

    /// <summary>The types its records are of: the catalog's own, or for a catalog of several each type it was made from that holds records.</summary>
    public IReadOnlyList<RecordKind> Kinds => _members.Value;

    /// <summary>The record's own type: the catalog's, or for a catalog of several types the one it was read as.</summary>
    public RecordKind KindOf(RecordSummary record) => _kinds?.GetValueOrDefault(record.FormKey) ?? Kind;

    /// <summary>One catalog of the records of several, each keeping its type.</summary>
    /// <param name="kind">What the catalog stands for, such as <see cref="RecordKinds.All"/>.</param>
    /// <param name="catalogs">The catalog of each type.</param>
    public static RecordCatalog Of(RecordKind kind, IEnumerable<RecordCatalog> catalogs)
    {
        List<RecordCatalog> all = [.. catalogs];
        var kinds = new Dictionary<FormKey, RecordKind>();
        foreach (var catalog in all)
        {
            foreach (var record in catalog.Records)
            {
                kinds.TryAdd(record.FormKey, catalog.Kind);
            }
        }
        return new(
            kind, [.. all.SelectMany(c => c.Records).DistinctBy(r => r.FormKey)], [.. all.SelectMany(c => c.Unreadable).DistinctBy(u => u.Plugin)], kinds);
    }

    public IReadOnlyList<RecordSummary> Records { get; }

    /// <summary>The catalog with records of the project's own after the load order's.</summary>
    public RecordCatalog With(IReadOnlyList<RecordSummary> created) => created.Count == 0 ? this : new(Kind, [.. Records, .. created], Unreadable, _kinds);

    /// <summary>Active plugins whose records could not be read; their records are missing.</summary>
    public IReadOnlyList<UnreadablePlugin> Unreadable { get; }

    public static RecordCatalog Read(GameData data, RecordKind kind)
    {
        var reader = new PluginReader(data);
        var records = RecordReaders.For(data.Source.Release);
        var group = TopGroups.Of(data.Source.Release, kind);
        var plugins = data.LoadOrder.Active.Select(p => p.ModKey).ToList();
        var perPlugin = new IReadOnlyList<RecordSummary>?[plugins.Count];
        var errors = new Contract.Problem?[plugins.Count];
        Parallel.For(0, plugins.Count, i => perPlugin[i] = !MayHold(data, plugins[i], group) ? []
            : Untrusted.Run(() => ReadPlugin(reader, records, plugins[i], kind)).TryGet(out var read, out errors[i]) ? read : null);

        var winners = new Dictionary<FormKey, RecordSummary>();
        foreach (var record in perPlugin.OfType<IReadOnlyList<RecordSummary>>().SelectMany(r => r))
        {
            winners[record.FormKey] = winners.TryGetValue(record.FormKey, out var earlier)
                ? record with { Overrides = [.. earlier.Overrides, .. record.Overrides] }
                : record;
        }
        return new RecordCatalog(
            kind,
            [.. winners.Values],
            [.. plugins.Zip(errors).Where(p => p.Second is not null).Select(p => new UnreadablePlugin(p.First, p.Second!))]);
    }

    // one whose groups cannot be told is opened, so it is reported if it cannot be read
    private static bool MayHold(GameData data, ModKey plugin, Mutagen.Bethesda.Plugins.RecordType? group) =>
        group is not { } label || data.PluginGroups.Of(plugin)?.Contains(label) != false;

    private static List<RecordSummary> ReadPlugin(PluginReader reader, IRecordReader records, ModKey plugin, RecordKind kind)
    {
        using var mod = reader.Open(plugin);
        return [.. kind.In(mod).Select(r => new RecordSummary(r.FormKey, r.EditorID, records.Name(r), [plugin], records.Type(r)))];
    }
}
