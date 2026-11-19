// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Entries;

/// <summary>The selected NPCs' factions, perks, spells, inventory and outfits, each with what put it there, given or taken out by hand.</summary>
internal sealed class NpcEntriesViewModel : ReactiveObject
{
    private readonly Func<EntriesChange, Task<ManualEditStep>> _change;
    private readonly Func<FormKey, string> _name;

    /// <param name="change">Makes a change to the selection as one undo step; returns it, with the records no writer could express it on.</param>
    /// <param name="name">A selected record's name, as the user knows it.</param>
    public NpcEntriesViewModel(Func<EntriesChange, Task<ManualEditStep>> change, Func<FormKey, string> name)
    {
        (_change, _name) = (change, name);
        Lists =
        [
            List(NpcEntryKind.Faction, Strings.ListFactions),
            List(NpcEntryKind.Perk, Strings.ListPerks),
            List(NpcEntryKind.Spell, Strings.ListSpells),
            List(NpcEntryKind.Item, Strings.EntriesInventory),
        ];
        Outfits = [Outfit(RecordLink.DefaultOutfit), Outfit(RecordLink.SleepOutfit)];
        Observable.Merge([.. Lists.Select(l => l.Change.ThrownExceptions), .. Outfits.Select(o => o.Link.Set.ThrownExceptions)])
            .Subscribe(e => Message = ProblemText.Of(e));
    }

    /// <summary>Whether any selected record is an NPC.</summary>
    public bool Applies
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Factions, perks, spells and inventory, in that order.</summary>
    public IReadOnlyList<EntryListViewModel> Lists { get; }

    /// <summary>The default and sleep outfits.</summary>
    public IReadOnlyList<OutfitViewModel> Outfits { get; }

    /// <summary>Why the last change was not, or not wholly, made.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public void Show(EntriesSelection selection)
    {
        Applies = selection.Npcs.Count > 0;
        foreach (var list in Lists)
        {
            list.Show(EntryRows.Of(list.Kind, selection), selection.Choices.GetValueOrDefault(list.Kind) ?? []);
        }
        foreach (var outfit in Outfits)
        {
            var links = selection.Npcs.SelectMany(n => n.Entries.Outfits.Where(o => o.Link == outfit.Link.Link).Select(o => (n.Record, Outfit: o))).ToList();
            outfit.Link.Show(links.Count > 0 ? links.Select(l => l.Outfit.Form).ToHashSet() : null, selection.Outfits);
            (outfit.Source, outfit.SourceTip) = links.Count > 0 ? EntrySources.Of(links.Select(l => (l.Record, l.Outfit.By)), selection.TraitName) : (null, null);
        }
    }

    /// <summary>Forgets why the last change was not made, once the selection moves on.</summary>
    public void ClearMessage()
    {
        Message = null;
        foreach (var item in (ISkippable[])[.. Lists, .. Outfits.Select(o => o.Link)])
        {
            item.Skipped = null;
        }
    }

    private EntryListViewModel List(NpcEntryKind kind, string name)
    {
        EntryListViewModel list = null!;
        return list = new EntryListViewModel(kind, name, change => ChangeAsync(list, Of(change)));
    }

    private OutfitViewModel Outfit(RecordLink link)
    {
        RecordLinkViewModel item = null!;
        item = new RecordLinkViewModel(link, RecordLabels.Link(link), form => ChangeAsync(item, (r, p, _, _, w) => ManualEdits.SetLink(r, p, link, form, w)));
        return new OutfitViewModel(item);
    }

    private static EntriesChange Of(EntryChange change) => NpcEntries.ListOf(change.Kind) is { } list
        ? (r, p, b, m, w) => ManualEdits.SetEntry(r, p, b, list, change.Form, change.Held, m, w)
        : (r, p, b, _, w) => ManualEdits.SetItem(r, p, b, change.Form, change.Held, change.Count, w);

    // the item changed is flagged with the records it was left out on
    private async Task ChangeAsync(ISkippable item, EntriesChange change)
    {
        var step = await _change(change).ConfigureAwait(true);
        (Message, item.Skipped) = SkippedText.Of(step, _name);
    }
}
