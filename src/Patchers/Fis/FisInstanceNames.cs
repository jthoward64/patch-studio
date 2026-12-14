// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis;

/// <summary>An item's name as its instance naming rule builds it from the item's own keywords, and the tag keywords it carries.</summary>
/// <remarks>Each rule set gives its first entry whose keywords the item has all of, before the name; keywords attached mods add in game are not known.</remarks>
internal sealed class FisInstanceNames(IModlistContext modlist)
{
    // the last record read on the thread, which a run asks of every slot Trait in turn
    [ThreadStatic]
    private static (IRecordContext Record, FisInstanceNames Names, Seen Seen)? _last;

    /// <summary>Whether the item has a naming rule, which its FIS tags then go through.</summary>
    public bool Named(IRecordContext record) => Of(record).Named;

    /// <summary>The name with the naming rule's words before it.</summary>
    public string? Visible(IRecordContext record) => Of(record).Visible;

    /// <summary>Whether a loaded keyword gives the item some FIS tag in the slot.</summary>
    public bool HasSlotKeyword(IRecordContext record, bool second) => second ? Of(record).Second : Of(record).First;

    /// <summary>The loaded keywords that give the item a FIS tag in the slot.</summary>
    public IEnumerable<(Mutagen.Bethesda.Plugins.FormKey Form, string EditorId)> SlotKeywords(IRecordContext record, bool second) =>
        record.Keywords.Select(k => (k, modlist.KeywordEditorId(k) ?? "")).Where(k => FisKeywords.IsSlot(k.Item2, second));

    private Seen Of(IRecordContext record)
    {
        if (_last is var (last, names, seen) && ReferenceEquals(last, record) && ReferenceEquals(names, this))
        {
            return seen;
        }
        var link = record.Link(RecordLink.InstanceNamingRule);
        var read = new Seen(
            link is not null, string.Join(' ', new[] { Prefix(record, link), record.Name }.Where(p => !string.IsNullOrEmpty(p))), SlotKeywords(record, false).Any(),
            SlotKeywords(record, true).Any());
        _last = (record, this, read);
        return read;
    }

    private string? Prefix(IRecordContext record, Mutagen.Bethesda.Plugins.FormKey? link) =>
        link is { } rule && modlist.Record(rule, "InstanceNamingRules")?.Record is IInstanceNamingRulesGetter rules
            ? string.Join(' ', rules.RuleSets
                .Select(set => (set.Names ?? []).FirstOrDefault(n => n.Keywords?.All(k => record.Keywords.Contains(k.FormKey)) ?? true)?.Name?.String)
                .Where(t => !string.IsNullOrEmpty(t)))
            : null;

    private sealed record Seen(bool Named, string Visible, bool First, bool Second);
}
