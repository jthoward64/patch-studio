// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Export;

/// <summary>The edits whose record shapes differ between games.</summary>
internal interface IRecordMutator
{
    bool CanSet(IMajorRecordGetter record, RecordField field);

    void Set(IMajorRecord record, RecordField field, double value);

    bool CanSetLink(IMajorRecordGetter record, RecordLink link);

    void SetLink(IMajorRecord record, RecordLink link, FormKey? value);

    bool CanSetFlag(IMajorRecordGetter record, RecordFlagKind flag);

    void SetFlag(IMajorRecord record, RecordFlagKind flag, bool on);

    bool HasAttachParentSlots(IMajorRecordGetter record);

    bool CanCarry(IMajorRecordGetter record, ObjectModProperty property);

    /// <summary>Takes properties off an object mod, one equal to each, then adds others after its own.</summary>
    void ChangeObjectModProperties(IMajorRecord record, IReadOnlyList<ObjectModProperty> removed, IReadOnlyList<ObjectModProperty> added);

    /// <summary>Whether the record carries effects, as a spell does.</summary>
    bool HasEffects(IMajorRecordGetter record);

    /// <summary>Whether the record keeps a description the game shows.</summary>
    bool HasDescription(IMajorRecordGetter record);

    void SetDescription(IMajorRecord record, string text);

    /// <summary>Whether the record keeps the text, and the one of several the index names.</summary>
    bool HasText(IMajorRecordGetter record, Contract.Edits.RecordText text, int? index) => false;

    void SetText(IMajorRecord record, Contract.Edits.RecordText text, int? index, string value) =>
        throw new NotSupportedException($"{record.GetType().Name} keeps no {text}");

    /// <summary>Gives the record these effects, each of its own kept with its conditions.</summary>
    void SetEffects(IMajorRecord record, IReadOnlyList<Contract.RecordEffect> effects);

    /// <summary>Whether the record is a recipe, taking ingredients and conditions.</summary>
    bool IsRecipe(IMajorRecordGetter record);

    /// <summary>Whether a condition can be written on the game's records.</summary>
    bool CanWrite(Contract.RecordCondition condition);

    /// <summary>Makes a recipe take these, in order.</summary>
    void SetIngredients(IMajorRecord record, IReadOnlyList<Contract.RecordIngredient> ingredients);

    /// <summary>Gives a recipe these conditions, in order; one with a <see cref="Contract.RecordCondition.Source"/> keeps what the view leaves out of the record's own.</summary>
    void SetConditions(IMajorRecord record, IReadOnlyList<Contract.RecordCondition> conditions);

    /// <summary>Whether the record has the list, such as an NPC's factions.</summary>
    bool HasEntries(IMajorRecordGetter record, Contract.RecordList list);

    /// <summary>Puts forms in a list of the record, with the ranks given where the list has ranks, and takes others out.</summary>
    void ChangeEntries(IMajorRecord record, Contract.RecordList list, IReadOnlyList<(FormKey Form, short Rank)> added, IReadOnlyList<FormKey> removed);

    /// <summary>Whether the record carries a name the game shows.</summary>
    bool CanName(IMajorRecordGetter record) => RecordNames.Carries(record);

    /// <summary>Sets the name the game shows; null clears it.</summary>
    void SetName(IMajorRecord record, string? name) => RecordNames.Write(record, name);

    /// <summary>Whether the record has object templates.</summary>
    bool HasObjectTemplates(IMajorRecordGetter record);

    /// <summary>Renames the record's object templates of one name.</summary>
    void RenameObjectTemplates(IMajorRecord record, string from, string to);

    /// <summary>Whether the record is an instance naming rule.</summary>
    bool HasNamingRules(IMajorRecordGetter record);

    /// <summary>Adds rule sets before the naming rule's own, one per set number in order, each holding its entries by order, then as given.</summary>
    void AddNamingRuleEntries(IMajorRecord record, IReadOnlyList<(int Set, int Order, string Text, IReadOnlyList<FormKey> Keywords)> entries);

    /// <summary>Adds slots after the record's own, in order, and takes others off.</summary>
    void ChangeAttachParentSlots(IMajorRecord record, IReadOnlyList<FormKey> added, IReadOnlyList<FormKey> removed);

    /// <summary>What overrides records that sit inside others, such as a cell, each carrying the record and its parents' headers but none of its children.</summary>
    /// <param name="patch">The plugin the overrides go in.</param>
    /// <param name="winner">The plugin whose versions are overridden.</param>
    /// <returns>Overrides one record, given its key and getter type.</returns>
    Func<FormKey, Type, IMajorRecord> NestedOverrides(IMod patch, IModGetter winner);

    /// <summary>Every record of a built plugin, nested ones included, parents before what they hold.</summary>
    IEnumerable<PatchRecord> Records(IMod patch);

    /// <summary>Whether the record is a leveled list, container, outfit or NPC that items can be added to and taken out of.</summary>
    bool CanDistributeTo(IMajorRecordGetter record);

    /// <summary>Whether the record's entries each have a chance of none, as a Fallout 4 leveled list's do.</summary>
    bool HasEntryChances(IMajorRecordGetter record);

    /// <summary>Adds an item after the record's own entries.</summary>
    void Distribute(IMajorRecord record, DistributeItem item);

    /// <summary>Whether the record holds the item as the game tells: a container's or NPC's counts of it summing to other than 0, any entry of it elsewhere.</summary>
    bool Holds(IMajorRecordGetter record, FormKey item);

    /// <summary>Takes out every entry the test passes, given in order its item, level and count as the game holds them, null for what the entries lack.</summary>
    void RemoveItems(IMajorRecord record, Func<FormKey, int?, int?, bool> takes);

    bool IsFormList(IMajorRecordGetter record);

    void AddToFormList(IMajorRecord record, FormKey item);

    /// <summary>Takes every occurrence of the form out of a form list.</summary>
    void RemoveFromFormList(IMajorRecord record, FormKey item);

    /// <summary>The armor addons an armor is built from; none for other records.</summary>
    IEnumerable<FormKey> Addons(IMajorRecordGetter record);

    /// <summary>Sets an armor's or armor addon's biped slots, as a flag per slot from 30.</summary>
    void SetBipedSlots(IMajorRecord record, uint flags);

    /// <summary>Defines a keyword with this editor ID in the patch.</summary>
    /// <param name="patch">The plugin written.</param>
    /// <param name="editorId">The keyword's editor ID.</param>
    /// <param name="id">The ID it takes in the patch; null for the patch's next.</param>
    FormKey DefineKeyword(IMod patch, string editorId, uint? id);

    void SetMasters(IMod patch, IEnumerable<ModKey> masters);

    /// <summary>Sets the author and description in the plugin's header.</summary>
    void SetHeader(IMod patch, string author, string description);
}
