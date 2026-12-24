// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>One record as the load order leaves it, before any Edit.</summary>
public interface IRecordContext
{
    /// <summary>The record.</summary>
    FormKey FormKey { get; }

    /// <summary>The last plugin in the load order to change it, whose version this is.</summary>
    ModKey Plugin { get; }

    /// <summary>The record type's name, such as <c>Armor</c>.</summary>
    string RecordType { get; }

    /// <summary>The record's editor ID, if it has one.</summary>
    string? EditorId { get; }

    /// <summary>The in-game name, in the game's language.</summary>
    string? Name { get; }

    /// <summary>The keywords the winning record carries.</summary>
    IReadOnlySet<FormKey> Keywords { get; }

    /// <summary>Its keywords, those Edits name by an editor ID the load order lacks included; <see cref="Keywords"/> where none do.</summary>
    IReadOnlySet<KeywordRef> KeywordRefs => Keywords.Select(k => (KeywordRef)new KeywordForm(k)).ToHashSet();

    /// <summary>The record before any Edit or runtime layer; itself for one as the load order leaves it.</summary>
    IRecordContext Base => this;

    /// <summary>The record with everything runtime frameworks may do to it by a roll done too; null when none rolls for it.</summary>
    IRecordContext? Possible => null;

    /// <summary>The biped slots it takes, by number from 30; null for a record without them.</summary>
    IReadOnlySet<int>? BipedSlots { get; }

    /// <summary>A numeric field's value; null for a record without it.</summary>
    double? Field(RecordField field);

    /// <summary>The form a field holds; null for a record without the field or with it empty.</summary>
    FormKey? Link(RecordLink link);

    /// <summary>Whether a flag is on; null for a record without it.</summary>
    bool? Flag(RecordFlagKind flag);

    /// <summary>The attach parent slots a Fallout 4 weapon, armor or object mod offers; null for a record without them.</summary>
    IReadOnlySet<FormKey>? AttachParentSlots { get; }

    /// <summary>A Fallout 4 object mod's properties, in order, except those adding keywords, which are its <see cref="Keywords"/>; null for other records.</summary>
    IReadOnlyList<ObjectModProperty>? ObjectModProperties { get; }

    /// <summary>The record's conditions, such as a Fallout 4 recipe's; null where the host does not read them.</summary>
    IReadOnlyList<RecordCondition>? Conditions { get; }

    /// <summary>What a recipe takes to make, in order; null for other records.</summary>
    IReadOnlyList<RecordIngredient>? Ingredients { get; }

    /// <summary>The entries Edits add to a Fallout 4 instance naming rule, in the order they apply; empty before any Edit and for other records.</summary>
    IReadOnlyList<AddNamingRuleEntry> NamingRuleEntries => [];

    /// <summary>The ranges Edits roll an NPC's stats from, by stat; empty before any Edit and for other records.</summary>
    IReadOnlyDictionary<NpcStat, StatRange> StatRanges => new Dictionary<NpcStat, StatRange>();

    /// <summary>A Fallout 4 instance naming rule's rule sets in order, the sets Edits add before its own, each set's names in order; null for other
    /// records.</summary>
    IReadOnlyList<IReadOnlyList<NamingRuleName>>? NamingRuleSets => null;

    /// <summary>A form list's forms, in order; null for other records.</summary>
    IReadOnlyList<FormKey>? FormListItems => null;

    /// <summary>A leveled list's, container's, outfit's or NPC's inventory entries, in order; null for other records.</summary>
    IReadOnlyList<RecordItem>? Items => null;

    /// <summary>A spell's, scroll's, enchantment's, ingestible's or ingredient's effects, in order; null for other records.</summary>
    IReadOnlyList<RecordEffect>? Effects { get; }

    /// <summary>The forms a list of the record holds; null for a record without the list.</summary>
    IReadOnlySet<FormKey>? Entries(RecordList list);

    /// <summary>
    /// The keywords of the costliest effect the record carries: its own for a magic item, its enchantment's for an armor or weapon, its
    /// taught spell's for a book; empty when it carries none; null where the host cannot tell.
    /// </summary>
    IReadOnlySet<FormKey>? EffectKeywords { get; }

    /// <summary>The effect <see cref="EffectKeywords"/> are of; null when the record carries none or the host cannot tell.</summary>
    FormKey? CostliestEffect => null;

    /// <summary>A fact about the record only its game's record shape holds; null for a record without it.</summary>
    string? Trait(RecordTrait trait);

    /// <summary>A text the game shows for the record beyond its name and description.</summary>
    /// <param name="text">Which text.</param>
    /// <param name="index">Which of several, as <see cref="Edits.SetText.Index"/> counts them; null for a text there is one of.</param>
    /// <returns>Null for a record without it, and where the host cannot tell.</returns>
    string? Text(Edits.RecordText text, int? index) => null;

    /// <summary>The winning record itself, for fields this view does not lift out.</summary>
    IMajorRecordGetter Record { get; }

    /// <summary>Whether the record carries the keyword with this editor ID.</summary>
    bool HasKeyword(string editorId);

    /// <summary>How often the record has been changed in place since it was made, so what is read of it can be kept until it changes again.</summary>
    int Changes => 0;
}
