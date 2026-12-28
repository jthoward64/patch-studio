// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Import;

/// <summary>Reads what Edits change, from records whose shapes differ between games.</summary>
internal interface IRecordReader
{
    /// <summary>The name the game shows for the record; null when it has none.</summary>
    string? Name(IMajorRecordGetter record) => RecordNames.Read(record);

    /// <summary>The field's value; null where the record type has no such field.</summary>
    double? Get(IMajorRecordGetter record, RecordField field);

    /// <summary>The value as setting the field stores it, such as rounded for one holding a whole number; as given where the record type has no such field.</summary>
    double Stored(IMajorRecordGetter record, RecordField field, double value);

    /// <summary>The form a link holds; null where the record type has no such link or it is empty.</summary>
    FormKey? Link(IMajorRecordGetter record, RecordLink link);

    /// <summary>Whether the record type has the link.</summary>
    bool HasLink(IMajorRecordGetter record, RecordLink link);

    /// <summary>Whether a flag is on; null where the record type has no such flag.</summary>
    bool? Flag(IMajorRecordGetter record, RecordFlagKind flag);

    /// <summary>A Fallout 4 weapon's, armor's or object mod's attach parent slots; null for other records.</summary>
    IReadOnlySet<FormKey>? AttachParentSlots(IMajorRecordGetter record);

    /// <summary>A Fallout 4 object mod's properties except those adding keywords; null for other records.</summary>
    IReadOnlyList<ObjectModProperty>? ObjectModProperties(IMajorRecordGetter record);

    /// <summary>A magic item's effects as <see cref="Contract.IRecordContext.Effects"/> gives them; null for other records.</summary>
    IReadOnlyList<Contract.RecordEffect>? Effects(IMajorRecordGetter record);

    /// <summary>The record's conditions as <see cref="Contract.IRecordContext.Conditions"/> gives them; null where they are not read.</summary>
    IReadOnlyList<Contract.RecordCondition>? Conditions(IMajorRecordGetter record);

    /// <summary>What a recipe takes as <see cref="Contract.IRecordContext.Ingredients"/> gives it; null for other records.</summary>
    IReadOnlyList<Contract.RecordIngredient>? Ingredients(IMajorRecordGetter record);

    /// <summary>The placed objects and NPCs in a plugin's cells, interior and exterior.</summary>
    IEnumerable<PlacedReference> PlacedReferences(IModGetter mod);

    /// <summary>A plugin's exterior cells, each with the worldspace it is in.</summary>
    IEnumerable<(FormKey Cell, FormKey Worldspace)> ExteriorCells(IModGetter mod);

    /// <summary>Whether the game's cells can have precombined meshes.</summary>
    bool HasPrecombines => false;

    /// <summary>What a cell's precombined meshes are built from; null for other records and a cell without any.</summary>
    Records.Precombines? Precombines(IMajorRecordGetter record) => null;

    /// <summary>The cells of a plugin a previs layer made whose precombined meshes it built, not their previs alone.</summary>
    IReadOnlyCollection<Mutagen.Bethesda.Plugins.FormKey> CombinedCells(Stream plugin, Mutagen.Bethesda.Plugins.ModKey name) => [];

    /// <summary>A list's forms as <see cref="Contract.IRecordContext.Entries"/> gives them; null where the record has no such list.</summary>
    IReadOnlySet<FormKey>? Entries(IMajorRecordGetter record, Contract.RecordList list);

    /// <summary>The rank of each faction an NPC is in; null for other records.</summary>
    IReadOnlyDictionary<FormKey, int>? FactionRanks(IMajorRecordGetter record);

    /// <summary>A trait as <see cref="Contract.IRecordContext.Trait"/> gives it; null where the record has no such trait.</summary>
    string? Trait(IMajorRecordGetter record, Contract.RecordTrait trait);

    /// <summary>A text as <see cref="Contract.IRecordContext.Text"/> gives it; null where the record has no such text.</summary>
    string? Text(IMajorRecordGetter record, RecordText text, int? index) => null;

    /// <summary>A leveled list's, container's, outfit's or NPC's entries; empty for other records.</summary>
    IReadOnlyList<(FormKey Item, short Level, int Count)> Contents(IMajorRecordGetter record);

    /// <summary>A form list's forms; empty for other records.</summary>
    IReadOnlyList<FormKey> FormListItems(IMajorRecordGetter record);

    /// <summary>A Fallout 4 instance naming rule's own rule sets in order, each set's names in order; null for other records.</summary>
    IReadOnlyList<IReadOnlyList<Contract.NamingRuleName>>? NamingRuleSets(IMajorRecordGetter record) => null;

    /// <summary>An armor's or weapon's type, as <see cref="Records.ItemTypes"/> names it, or a Fallout 4 keyword's type; null for other records.</summary>
    string? Type(IMajorRecordGetter record);

    /// <summary>An armor's addons; empty for other records.</summary>
    IReadOnlyList<FormKey> Addons(IMajorRecordGetter record);

    /// <summary>The armor an armor is a copy of, such as an enchanted one; null for other records and an armor of its own.</summary>
    FormKey? Template(IMajorRecordGetter record);

    /// <summary>An armor addon's world model files, both sexes', as written in the record; empty for other records.</summary>
    IReadOnlyList<string> WorldModels(IMajorRecordGetter record);

    /// <summary>The races an armor addon is built for, its additional races included; empty for other records.</summary>
    IReadOnlySet<FormKey> Races(IMajorRecordGetter record);

    /// <summary>The model files the record is drawn from, as a <see cref="Records.MeshKey"/>; null for an armor, drawn through its addons, and for a record without models.</summary>
    /// <param name="record">The record.</param>
    /// <param name="textures">Whether what overrides the models' textures counts too.</param>
    string? Meshes(IMajorRecordGetter record, bool textures);
}
