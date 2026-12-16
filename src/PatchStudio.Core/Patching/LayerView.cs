// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist as Recipes asked about records below a point in the layer stack see it: each record with the Edits of the layers below and
/// what installed frameworks do to it, and the records those layers create.</summary>
/// <param name="modlist">The load order.</param>
/// <param name="below">The layers below.</param>
/// <param name="made">The records the project creates, before any Edit, by FormKey; null for another.</param>
/// <param name="baseline">What installed frameworks do to a record.</param>
internal sealed class LayerView(
    IModlistContext modlist, LayersBelow below, Func<FormKey, IRecordContext?> made, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline) : ForwardedModlist(modlist)
{
    private readonly ConcurrentDictionary<(FormKey Form, string Type), IRecordContext?> _seen = new();
    private readonly ConcurrentDictionary<string, IReadOnlyList<FormKey>> _made = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Lazy<IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>?>> _used = new(StringComparer.Ordinal);

    /// <summary>The layers below.</summary>
    public LayersBelow Below => below;

    public override IRecordContext? Record(FormKey form, string recordType) => _seen.GetOrAdd((form, recordType), key => Read(key.Form, key.Type));

    public override IReadOnlyList<FormKey> Made(string recordType) =>
        _made.GetOrAdd(recordType, type => [.. below.Made.Where(f => made(f)?.RecordType == type).OrderBy(f => f.ID)]);

    public override IReadOnlyList<FormKey>? FormsOf(string recordType) =>
        Inner.FormsOf(recordType) is var listed && Made(recordType) is { Count: > 0 } made ? [.. listed ?? [], .. made] : listed;

    /// <remarks>A keyword the Edits below add counts as used by the plugin defining the record they add it to; one they take off every record of the
    /// type stays.</remarks>
    public override IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType) =>
        _used.GetOrAdd(recordType, type => new(() => Used(type))).Value;

    private IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? Used(string recordType)
    {
        var listed = Inner.KeywordsUsedOn(recordType);
        var added = below.All()
            .Where(e => e.Edit.Change is AddKeyword && (Inner.IsRecordType(e.Edit.Target, recordType) == true || made(e.Edit.Target)?.RecordType == recordType))
            .Select(e => (Keyword: ((AddKeyword)e.Edit.Change).Keyword switch { KeywordForm form => form.FormKey, RuntimeKeyword named => Inner.FindKeyword(named.EditorId), _ => null }, e.Edit.Target.ModKey))
            .Where(k => k.Keyword is not null)
            .ToList();
        if (added.Count == 0)
        {
            return listed;
        }
        var used = (listed ?? new Dictionary<FormKey, IReadOnlySet<ModKey>>()).ToDictionary(u => u.Key, u => new HashSet<ModKey>(u.Value));
        foreach (var (keyword, plugin) in added)
        {
            if (!used.TryGetValue(keyword!.Value, out var plugins))
            {
                used[keyword.Value] = plugins = [];
            }
            plugins.Add(plugin);
        }
        return used.ToDictionary(u => u.Key, IReadOnlySet<ModKey> (u) => u.Value);
    }

    /// <summary>What installed frameworks do to the record as the layers below leave the records.</summary>
    /// <param name="record">The record before any Edit.</param>
    public IEnumerable<AppliedEdit> Baseline(IRecordContext record) => baseline(record);

    /// <summary>The record as the layers below and installed frameworks leave it.</summary>
    /// <param name="record">The record before any Edit.</param>
    public IRecordContext Of(IRecordContext record) => EffectiveContext.Of(record, below.On(record.FormKey).Concat(baseline(record)).Select(e => e.Edit), Inner);

    private IRecordContext? Read(FormKey form, string recordType)
    {
        if (!below.Has(form))
        {
            return null;
        }
        var record = Inner.Record(form, recordType) ?? (below.Made.Contains(form) && made(form) is { } own && own.RecordType == recordType ? own : null);
        return record is null ? null : Of(record);
    }
}
