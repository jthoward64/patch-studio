// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>Every record of one type in a load order, at the plugin that wins it.</summary>
public sealed class RecordCatalog
{
    private RecordCatalog(RecordKind kind, IReadOnlyList<RecordSummary> records, IReadOnlyList<UnreadablePlugin> unreadable)
    {
        Kind = kind;
        Records = records;
        Unreadable = unreadable;
        _byKey = new(() => records.ToDictionary(r => r.FormKey));
        _byPlugin = new(() => records.ToLookup(r => r.Plugin));
    }

    private readonly Lazy<Dictionary<FormKey, RecordSummary>> _byKey;
    private readonly Lazy<ILookup<ModKey, RecordSummary>> _byPlugin;

    /// <summary>The records a plugin wins.</summary>
    public IEnumerable<RecordSummary> WonBy(ModKey plugin) => _byPlugin.Value[plugin];

    /// <summary>The record with this FormKey, if the catalog has it.</summary>
    public RecordSummary? Find(FormKey key) => _byKey.Value.GetValueOrDefault(key);

    public RecordKind Kind { get; }

    public IReadOnlyList<RecordSummary> Records { get; }

    /// <summary>The catalog with records of the project's own after the load order's.</summary>
    public RecordCatalog With(IReadOnlyList<RecordSummary> created) => created.Count == 0 ? this : new(Kind, [.. Records, .. created], Unreadable);

    /// <summary>Active plugins whose records could not be read; their records are missing.</summary>
    public IReadOnlyList<UnreadablePlugin> Unreadable { get; }

    public static RecordCatalog Read(GameData data, RecordKind kind)
    {
        var reader = new PluginReader(data);
        var records = RecordReaders.For(data.Source.Release);
        var groups = TopGroups.Of(data.Source.Release, kind);
        var plugins = data.LoadOrder.Active.Select(p => p.ModKey).ToList();
        var perPlugin = new IReadOnlyList<RecordSummary>?[plugins.Count];
        var errors = new Contract.Problem?[plugins.Count];
        Parallel.For(0, plugins.Count, i => perPlugin[i] = !MayHold(data, plugins[i], groups) ? []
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
    private static bool MayHold(GameData data, ModKey plugin, IReadOnlySet<Mutagen.Bethesda.Plugins.RecordType>? groups) =>
        groups is null || data.PluginGroups.Of(plugin) is not { } held || held.Overlaps(groups);

    private static List<RecordSummary> ReadPlugin(PluginReader reader, IRecordReader records, ModKey plugin, RecordKind kind)
    {
        using var mod = reader.Open(plugin);
        return [.. kind.In(mod).Select(r => new RecordSummary(r.FormKey, r.EditorID, (r as INamedGetter)?.Name, [plugin], records.Type(r)))];
    }
}
