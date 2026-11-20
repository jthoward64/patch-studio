// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis;

/// <summary>An item's name as its instance naming rule builds it from the item's own keywords, and the tag keywords it carries.</summary>
/// <remarks>Each rule set gives its first entry whose keywords the item has all of, before the name; keywords attached mods add in game are not known.</remarks>
internal sealed class FisInstanceNames(IModlistContext modlist)
{
    private readonly ConditionalWeakTable<IRecordContext, Seen> _seen = [];

    /// <summary>Whether the item has a naming rule, which its FIS tags then go through.</summary>
    public static bool Named(IRecordContext record) => record.Link(RecordLink.InstanceNamingRule) is not null;

    /// <summary>The name with the naming rule's words before it.</summary>
    public string? Visible(IRecordContext record) => Of(record).Visible;

    /// <summary>Whether a loaded keyword gives the item some FIS tag in the slot.</summary>
    public bool HasSlotKeyword(IRecordContext record, bool second) => second ? Of(record).Second : Of(record).First;

    /// <summary>The loaded keywords that give the item a FIS tag in the slot.</summary>
    public IEnumerable<(Mutagen.Bethesda.Plugins.FormKey Form, string EditorId)> SlotKeywords(IRecordContext record, bool second) =>
        record.Keywords.Select(k => (k, modlist.KeywordEditorId(k) ?? "")).Where(k => FisKeywords.IsSlot(k.Item2, second));

    private Seen Of(IRecordContext record) => _seen.GetValue(record, r => new Seen(
        string.Join(' ', new[] { Prefix(r), r.Name }.Where(p => !string.IsNullOrEmpty(p))),
        SlotKeywords(r, false).Any(),
        SlotKeywords(r, true).Any()));

    private string? Prefix(IRecordContext record) =>
        record.Link(RecordLink.InstanceNamingRule) is { } link && modlist.Record(link, "InstanceNamingRules")?.Record is IInstanceNamingRulesGetter rules
            ? string.Join(' ', rules.RuleSets
                .Select(set => (set.Names ?? []).FirstOrDefault(n => n.Keywords?.All(k => record.Keywords.Contains(k.FormKey)) ?? true)?.Name?.String)
                .Where(t => !string.IsNullOrEmpty(t)))
            : null;

    private sealed record Seen(string Visible, bool First, bool Second);
}
