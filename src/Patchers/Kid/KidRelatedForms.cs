// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>What besides itself a filter form finds (ItemData.cpp:81-238): the books teaching a spell, the locations within one.</summary>
/// <param name="modlist">Finds the forms' types and form lists' members.</param>
/// <param name="recordType">The record type the line distributes to.</param>
/// <param name="keyword">The filter for a keyword.</param>
internal sealed class KidRelatedForms(IModlistContext modlist, string recordType, Func<FormKey, RuleFilter> keyword)
{
    public const string Keyword = "Keyword";

    private const string FormList = "FormList";

    // how many parents of a location are followed, past any nesting there is
    private const int Parents = 8;

    // the form types KID filters by (FormData.cpp:109-147)
    private static readonly string[] Types =
    [
        Keyword, "Armor", "Weapon", "Ammunition", "MagicEffect", "Ingestible", "Scroll", "Location", "Ingredient", "Book", "MiscItem", "Key", "SoulGem", "Activator", "Flora",
        "Furniture", "Race", "TalkingActivator", "ObjectEffect", "EffectShader", "VisualEffect", "ArtObject", "MusicType", "Faction", "Spell", "Projectile", "EquipType",
        "VoiceType", "LeveledItem", "Water", "Perk", FormList,
    ];

    /// <summary>The form's type.</summary>
    /// <returns>Known, with null for a form KID drops as a filter; else whether the host cannot tell.</returns>
    public (bool Known, string? Type) TypeOf(FormKey form)
    {
        var known = true;
        foreach (var type in Types)
        {
            switch (modlist.IsRecordType(form, type))
            {
                case true:
                    return (true, type);
                case null:
                    known = false;
                    break;
                default:
                    break;
            }
        }
        return (known, null);
    }

    /// <summary>The records of the line's type the form finds besides itself; null for none.</summary>
    public RuleFilter? Of(FormKey form, string type) => Of(form, type, []);

    private RuleFilter? Of(FormKey form, string? type, HashSet<FormKey> within) => (recordType, type) switch
    {
        ("Race", "Spell") => new InList(RecordList.Spells, form),
        ("Ammunition", "Projectile") => new LinksTo(RecordLink.Projectile, form),
        ("Ingestible" or "Ingredient" or "Scroll" or "Spell" or "ObjectEffect", "MagicEffect") => new InList(RecordList.Effects, form),
        ("Location", "Location") => Inside(form, Parents),
        (_, FormList) => Listed(form, within),
        ("Race", "Armor" or "ArtObject")
            or ("Location", "MusicType" or "Faction")
            or ("MagicEffect", "Projectile" or "EffectShader" or "VisualEffect" or "ArtObject" or "Perk")
            or ("Flora", "Ingestible" or "Ingredient" or "MiscItem" or "LeveledItem")
            or ("Book" or "Furniture", "Spell")
            or ("Armor" or "Weapon" or "ObjectEffect", "ObjectEffect")
            or ("Armor" or "Weapon" or "Ingestible" or "Ingredient" or "Scroll" or "Spell", "EquipType")
            or ("TalkingActivator", "VoiceType")
            or ("Activator", "Water")
            or ("Spell", "Perk") => Undecided(form),
        _ => null,
    };

    private static RuleFilter Inside(FormKey form, int parents)
    {
        var direct = new LinksTo(RecordLink.ParentLocation, form);
        return parents == 1 ? direct : new AnyOf([direct, new LinkedRecord(RecordLink.ParentLocation, "Location", Inside(form, parents - 1))]);
    }

    // any member finds what it would as a filter; an enchantment also by the list it is restricted to
    private RuleFilter? Listed(FormKey list, HashSet<FormKey> within)
    {
        if (!within.Add(list))
        {
            return null;
        }
        if (modlist.Record(list, FormList)?.FormListItems is not { } items)
        {
            return Undecided(list);
        }
        List<RuleFilter> found = [.. recordType == "ObjectEffect" ? [Undecided(list)] : Array.Empty<RuleFilter>()];
        foreach (var item in items)
        {
            var type = TypeOf(item).Type;
            if (type == Keyword)
            {
                found.Add(keyword(item));
                continue;
            }
            found.Add(new FormIs(item));
            if (Of(item, type, within) is { } related)
            {
                found.Add(related);
            }
        }
        return new AnyOf(found);
    }

    private static FrameworkFilter Undecided(FormKey form) => new(KidFramework.Id, "relatedForm", FormRefs.Tilde(form));
}
