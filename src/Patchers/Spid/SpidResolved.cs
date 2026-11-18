// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Spid;

/// <summary>An entry with its forms looked up as SPID does at data load (FormData.h:602-651, :307-358, LookupForms.cpp:12-75).</summary>
/// <param name="Entry">The line.</param>
/// <param name="Type">What it distributes; a Form line's type inferred.</param>
/// <param name="Change">What it does to an NPC: simulated for keywords and items of one count, carried as written otherwise.</param>
/// <param name="All">Forms the NPC must all have.</param>
/// <param name="Not">Forms the NPC must have none of.</param>
/// <param name="Match">Forms the NPC must have one of; none means any.</param>
internal sealed record SpidResolved(
    SpidEntry Entry, SpidType Type, Change Change, IReadOnlyList<SpidFilterForm> All, IReadOnlyList<SpidFilterForm> Not, IReadOnlyList<SpidFilterForm> Match)
{
    /// <summary>The framework's writer ID, which <see cref="FrameworkAction"/>s carry.</summary>
    public const string Framework = "spid";

    private static readonly string[] BoundObjects =
        ["Armor", "Weapon", "Ammunition", "MiscItem", "Book", "Ingestible", "Ingredient", "Scroll", "SoulGem", "Key", "Light", "LeveledItem"];

    /// <returns>Null for an entry SPID drops: its form not found or of a type it cannot take, an ALL filter not found, or every NOT or
    /// every MATCH filter not found.</returns>
    public static SpidResolved? Resolve(SpidEntry entry, IModlistContext modlist)
    {
        if (Distributed(entry, modlist) is not { } distributed || Filters(entry.Forms, modlist) is not { } filters)
        {
            return null;
        }
        return new SpidResolved(entry, distributed.Type, distributed.Change, filters.All, filters.Not, filters.Match);
    }

    private static (SpidType Type, Change Change)? Distributed(SpidEntry entry, IModlistContext modlist)
    {
        var type = entry.Type == SpidType.Form ? Inferred(entry.Form, modlist) : entry.Type;
        if (type is not { } known)
        {
            return null;
        }
        if (known == SpidType.Keyword)
        {
            return entry.Form.Keyword(modlist) is { } keyword ? (known, new AddKeyword(keyword)) : null;
        }
        if (entry.Form.Form(modlist) is not { } form)
        {
            return null;
        }
        bool Is(string recordType) => modlist.IsRecordType(form, recordType) == true;
        Change carried = new FrameworkAction(Framework, entry.Key, entry.Value);
        // a form of a type the key cannot take drops the entry; factions and perks join at rank 1 (Distribute.cpp:21-34)
        var change = known switch
        {
            SpidType.Item => (Change?)(entry.Count.Min == entry.Count.Max && entry.Count.Min is > 0 and <= short.MaxValue ? new DistributeItem(form, Count: (short)entry.Count.Min) : carried),
            SpidType.Faction => Is("Faction") ? new AddEntry(RecordList.Factions, form, 1) : null,
            SpidType.Perk => Is("Perk") ? new AddEntry(RecordList.Perks, form, 1) : null,
            SpidType.Spell => Is("Spell") || Is("LeveledSpell") ? new AddEntry(RecordList.Spells, form) : null,
            SpidType.LevSpell => Is("LeveledSpell") ? new AddEntry(RecordList.Spells, form) : null,
            SpidType.Shout => Is("Shout") ? new AddEntry(RecordList.Spells, form) : null,
            // a package goes in at its index, which is not kept; a form list sets an override package list, carried as written
            SpidType.Package => Is("Package") ? new AddEntry(RecordList.Packages, form) : carried,
            SpidType.Outfit => Is("Outfit") ? new SetLink(RecordLink.DefaultOutfit, form) : null,
            SpidType.SleepOutfit => Is("Outfit") ? new SetLink(RecordLink.SleepOutfit, form) : null,
            SpidType.Skin => Is("Armor") ? new SetLink(RecordLink.Skin, form) : null,
            _ => carried,
        };
        return change is null ? null : (known, change);
    }

    // a Form line naming no form found by editor ID creates a keyword (FormData.h:258-259, LookupForms.cpp:34-75)
    private static SpidType? Inferred(SpidReference reference, IModlistContext modlist)
    {
        if (reference.Form(modlist) is not { } form)
        {
            return reference is SpidReference.EditorId ? SpidType.Keyword : null;
        }
        bool Is(string type) => modlist.IsRecordType(form, type) == true;
        return modlist.KeywordEditorId(form) is not null ? SpidType.Keyword
            : Is("Spell") || Is("LeveledSpell") ? SpidType.Spell
            : Is("Perk") ? SpidType.Perk
            : Is("Shout") ? SpidType.Shout
            : Is("Outfit") ? SpidType.Outfit
            : Is("Faction") ? SpidType.Faction
            : Is("Package") || Is("FormList") ? SpidType.Package
            : BoundObjects.Any(Is) ? SpidType.Item
            : null;
    }

    private static (List<SpidFilterForm> All, List<SpidFilterForm> Not, List<SpidFilterForm> Match)? Filters(SpidForms forms, IModlistContext modlist)
    {
        List<SpidFilterForm> all = [];
        foreach (var reference in forms.All)
        {
            if (Find(reference, modlist) is not { } found)
            {
                return null;
            }
            all.Add(found);
        }
        // a NOT or MATCH form not found, or of a type SPID does not match, is dropped
        List<SpidFilterForm> Kept(IReadOnlyList<SpidReference> references) =>
            [.. references.Select(r => Find(r, modlist)).OfType<SpidFilterForm>().Where(f => f.Type is not ("Keyword" or "Other"))];
        var not = Kept(forms.Not);
        var match = Kept(forms.Match);
        return (forms.Not.Count > 0 && not.Count == 0) || (forms.Match.Count > 0 && match.Count == 0) ? null : (all, not, match);
    }

    private static SpidFilterForm? Find(SpidReference reference, IModlistContext modlist) => reference switch
    {
        SpidReference.PluginFile plugin => modlist.LoadOrder.Any(p => p.FileName.String.Equals(plugin.Name, StringComparison.OrdinalIgnoreCase))
            ? new SpidFilterForm(SpidFilterForm.PluginType, default, plugin.Name)
            : null,
        _ => reference.Form(modlist) is { } form ? SpidFilterForm.Classify(form, modlist) : null,
    };
}
