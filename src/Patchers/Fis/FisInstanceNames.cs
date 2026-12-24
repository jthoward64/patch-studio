// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis;

/// <summary>An item's name as its instance naming rule builds it from the item's own keywords, and the tag keywords it carries.</summary>
/// <remarks>Each rule set gives its first entry whose keywords the item has all of, before the name; keywords attached mods add in game are not known.</remarks>
/// <param name="modlist">The modlist naming rules are read through.</param>
internal sealed class FisInstanceNames(IModlistContext modlist)
{
    // each record read once while its context lives, as a run asks every slot Trait of it and the Traits panel every record of each slot Trait
    private readonly ConditionalWeakTable<IRecordContext, Reading> _seen = [];
    private readonly ConditionalWeakTable<IModlistContext, FisInstanceNames> _through = [];

    /// <summary>The names as read through another modlist, such as <see cref="RecipeAsk.Modlist"/>.</summary>
    public FisInstanceNames Through(IModlistContext seen) => ReferenceEquals(seen, modlist) ? this : _through.GetValue(seen, static m => new FisInstanceNames(m));

    /// <summary>Whether the item has a naming rule, which its FIS tags then go through.</summary>
    public bool Named(IRecordContext record) => Of(record).Named;

    /// <summary>The name with the naming rule's words before it.</summary>
    public string? Visible(IRecordContext record) => Of(record).Visible;

    /// <summary>Whether a keyword gives the item some FIS tag in the slot.</summary>
    public bool HasSlotKeyword(IRecordContext record, bool second) => second ? Of(record).Second : Of(record).First;

    /// <summary>The keywords that give the item a FIS tag in the slot, those only the game or an Edit makes included.</summary>
    public IEnumerable<(KeywordRef Keyword, string EditorId)> SlotKeywords(IRecordContext record, bool second) =>
        record.KeywordRefs.Select(k => (k, EditorId(k))).Where(k => FisKeywords.IsSlot(k.Item2, second));

    private string EditorId(KeywordRef keyword) => keyword switch
    {
        KeywordForm loaded => modlist.KeywordEditorId(loaded.FormKey) ?? "",
        RuntimeKeyword runtime => runtime.EditorId,
    };

    private Seen Of(IRecordContext record)
    {
        if (_seen.TryGetValue(record, out var kept) && kept.Changes == record.Changes)
        {
            return kept.Seen;
        }
        var reading = new Reading(record.Changes, Read(record));
        _seen.AddOrUpdate(record, reading);
        return reading.Seen;
    }

    private Seen Read(IRecordContext record)
    {
        var link = record.Link(RecordLink.InstanceNamingRule);
        return new Seen(
            link is not null, string.Join(' ', new[] { Prefix(record, link), record.Name }.Where(p => !string.IsNullOrEmpty(p))), SlotKeywords(record, false).Any(),
            SlotKeywords(record, true).Any());
    }

    private string? Prefix(IRecordContext record, Mutagen.Bethesda.Plugins.FormKey? link) =>
        link is { } form && modlist.Record(form, "InstanceNamingRules") is { } rule
            ? string.Join(' ', FisNamingSets.Of(rule).Select(set => FisNamingSets.First(set, record)?.Text).Where(t => !string.IsNullOrEmpty(t)))
            : null;

    private sealed record Seen(bool Named, string Visible, bool First, bool Second);

    private sealed record Reading(int Changes, Seen Seen);
}
