// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>
/// The elements of Fallout 4 records Complex Sorter's rules may read, named as xEdit 4.1.5 names them: every record's header, editor ID, name,
/// keywords and model, and each item type's own the shipped rules read.
/// </summary>
internal static class CsSchema
{
    private static readonly ConcurrentDictionary<string, CsStructField> Roots = new(StringComparer.Ordinal);

    /// <summary>A record of a signature as a struct of its elements, whose value is the record.</summary>
    public static CsStructField Root(string signature) =>
        Roots.GetOrAdd(signature, s => new CsStructField(s, null, v => v, [.. Common(s), .. Own(s)]));

    private static IEnumerable<CsField> Common(string signature) =>
    [
        CsFields<CsRecord>.Struct("Record Header", null, r => r,
            CsFields<CsRecord>.Text("Signature", null, r => r.Signature),
            CsFields<CsRecord>.Text("FormID", null, r => r.ShortName),
            CsFields<IMajorRecordGetter>.Flags("Record Flags", null, r => (uint)r.MajorRecordFlagsRaw, CsFlagNames.Record(signature))),
        CsFields<CsRecord>.Text("EDID - Editor ID", "EDID", r => r.Context.EditorId),
        CsFields<CsRecord>.Text("FULL - Name", "FULL", r => r.FullName),
        CsFields<IKeywordedGetter<IKeywordGetter>>.Keywords("KWDA - Keywords", "KWDA", r => r.Keywords, Keyword, CsEditKind.Keyword, c => c.Keywords),
        CsFields<IModeledGetter>.Struct("Model", "MODL", r => r.Model,
            CsFields<IModelGetter>.Text("MODL - Model FileName", "MODL", m => m.File)),
    ];

    private static CsField[] Own(string signature) => signature switch
    {
        "ALCH" => Ingestible,
        "AMMO" => Ammunition,
        "ARMO" => Armor,
        "ARMA" => ArmorAddon,
        "BOOK" => Book,
        "COBJ" => Recipe,
        "KEYM" => Key,
        "LVLI" => LeveledItem,
        "MISC" => MiscItem,
        "NOTE" => Holotape,
        "OMOD" => ObjectMod,
        "QUST" => Quest,
        "WEAP" => Weapon,
        _ => [],
    };

    private static CsField Keyword => CsFields<IFormLinkGetter<IKeywordGetter>>.Link("Keyword", null, k => k);

    private static CsField[] Ingestible =>
    [
        CsFields<IIngestibleGetter>.Link("PTRN - Preview Transform", "PTRN", r => r.PreviewTransform),
        CsFields<IIngestibleGetter>.Float("DATA - Weight", "DATA", r => r.Weight, RecordField.Weight),
        CsFields<IIngestibleGetter>.Flat("ENIT - Effect Data", "ENIT",
            CsFields<IIngestibleGetter>.Number("Value", null, r => r.Value, RecordField.Value),
            CsFields<IIngestibleGetter>.Link("Addiction", null, r => r.Addiction),
            CsFields<IIngestibleGetter>.Float("Addiction Chance", null, r => r.AddictionChance),
            CsFields<IIngestibleGetter>.Link("Sound - Consume", null, r => r.ConsumeSound)),
        new CsListField("Effects", null, v => (v as CsRecord)?.Context.Effects,
            CsFields<RecordEffect>.Struct("Effect", null, e => e,
                CsFields<RecordEffect>.Link<IMagicEffectGetter>("EFID - Base Effect", "EFID", e => e.Effect is { } form ? new FormLink<IMagicEffectGetter>(form) : null))),
    ];

    private static CsField[] Ammunition =>
    [
        CsFields<IAmmunitionGetter>.Link("PTRN - Preview Transform", "PTRN", r => r.PreviewTransform),
        CsFields<IAmmunitionGetter>.Flat("DATA - Data", "DATA",
            CsFields<IAmmunitionGetter>.Number("Value", null, r => r.Value, RecordField.Value),
            CsFields<IAmmunitionGetter>.Float("Weight", null, r => r.Weight, RecordField.Weight)),
        CsFields<IAmmunitionGetter>.Flat("DNAM - DNAM", "DNAM",
            CsFields<IAmmunitionGetter>.Link("Projectile", null, r => r.Projectile),
            CsFields<IAmmunitionGetter>.Flags("Flags", null, r => (ulong)r.Flags, CsFlagNames.Ammunition),
            CsFields<IAmmunitionGetter>.Float("Damage", null, r => r.Damage, RecordField.Damage),
            CsFields<IAmmunitionGetter>.Number("Health", null, r => r.Health)),
        CsFields<IAmmunitionGetter>.Text("ONAM - Short Name", "ONAM", r => r.ShortName?.String),
    ];

    private static CsField[] Armor =>
    [
        CsFields<IArmorGetter>.Link("PTRN - Preview Transform", "PTRN", r => r.PreviewTransform),
        BipedBody<IArmorGetter>(r => r.BipedBodyTemplate?.FirstPersonFlags),
        CsFields<IArmorGetter>.Link("RNAM - Race", "RNAM", r => r.Race),
        CsFields<IArmorGetter>.Link("INRD - Instance Naming", "INRD", r => r.InstanceNaming, RecordLink.InstanceNamingRule),
        new CsListField("Models", null, Armatures,
            CsFields<IArmorAddonModelGetter>.Struct("Model", null, m => m,
                CsFields<IArmorAddonModelGetter>.Number("INDX - Addon Index", "INDX", m => m.AddonIndex),
                CsFields<IArmorAddonModelGetter>.Link("MODL - Armor Addon", "MODL", m => m.ArmorAddon))),
        CsFields<IArmorGetter>.Flat("FNAM - FNAM", "FNAM",
            CsFields<IArmorGetter>.Number("Armor Rating", null, r => r.ArmorRating, RecordField.ArmorRating)),
        CsFields<IArmorGetter>.List("DAMA - Resistances", "DAMA", r => r.Resistances,
            CsFields<IArmorResistanceGetter>.Struct("Resistance", null, d => d,
                CsFields<IArmorResistanceGetter>.Link("Damage Type", null, d => d.DamageType),
                CsFields<IArmorResistanceGetter>.Number("Value", null, d => d.Value))),
        CsFields<IArmorGetter>.Keywords("APPR - Attach Parent Slots", "APPR", r => r.AttachParentSlots, Keyword, CsEditKind.AttachParentSlot, c => c.AttachParentSlots),
        ObjectTemplate<IArmorGetter>(r => r.ObjectTemplates?.Count),
    ];

    private static CsField[] ArmorAddon =>
    [
        BipedBody<IArmorAddonGetter>(r => r.BodyTemplate?.FirstPersonFlags),
        CsFields<IArmorAddonGetter>.Link("RNAM - Race", "RNAM", r => r.Race),
        CsFields<IArmorAddonGetter>.List("Additional Races", null, r => r.AdditionalRaces,
            CsFields<IFormLinkGetter<IRaceGetter>>.Link("MODL - Race", "MODL", l => l)),
    ];

    private static CsField[] Book =>
    [
        CsFields<IBookGetter>.Link("PTRN - Preview Transform", "PTRN", r => r.PreviewTransform),
        CsFields<IBookGetter>.Link("FIMD - Featured Item Message", "FIMD", r => r.FeaturedItemMessage),
        CsFields<IBookGetter>.Flat("DATA - Data", "DATA",
            CsFields<IBookGetter>.Number("Value", null, r => r.Value, RecordField.Value),
            CsFields<IBookGetter>.Float("Weight", null, r => r.Weight, RecordField.Weight)),
        CsFields<IBookGetter>.Link("INAM - Inventory Art", "INAM", r => r.InventoryArt),
    ];

    private static CsField[] Recipe =>
    [
        CsFields<IConstructibleObjectGetter>.Link("CNAM - Created Object", "CNAM", r => r.CreatedObject),
        CsFields<IConstructibleObjectGetter>.Link("BNAM - Workbench Keyword", "BNAM", r => r.WorkbenchKeyword, RecordLink.WorkbenchKeyword),
        CsFields<IConstructibleObjectGetter>.Keywords("FNAM - Category", "FNAM", r => r.Categories, Keyword, null, c => c.Entries(RecordList.Categories)),
    ];

    private static CsField[] Key =>
    [
        CsFields<IKeyGetter>.Link("PTRN - Preview Transform", "PTRN", r => r.PreviewTransform),
        CsFields<IKeyGetter>.Flat("DATA - DATA", "DATA",
            CsFields<IKeyGetter>.Number("Value", null, r => r.Value, RecordField.Value),
            CsFields<IKeyGetter>.Float("Weight", null, r => r.Weight, RecordField.Weight)),
    ];

    private static CsField[] LeveledItem =>
    [
        CsFields<ILeveledItemGetter>.List("Leveled List Entries", null, r => r.Entries,
            CsFields<ILeveledItemEntryGetter>.Struct("Leveled List Entry", null, e => e,
                CsFields<ILeveledItemEntryGetter>.Struct("LVLO - Base Data", "LVLO", e => e.Data,
                    CsFields<ILeveledItemEntryDataGetter>.Number("Level", null, d => d.Level),
                    CsFields<ILeveledItemEntryDataGetter>.Link("Reference", null, d => d.Reference),
                    CsFields<ILeveledItemEntryDataGetter>.Number("Count", null, d => d.Count)))),
        CsFields<ILeveledItemGetter>.Text("ONAM - Override Name", "ONAM", r => r.OverrideName?.String),
    ];

    private static CsField[] MiscItem =>
    [
        CsFields<IMiscItemGetter>.Link("PTRN - Preview Transform", "PTRN", r => r.PreviewTransform),
        CsFields<IMiscItemGetter>.Link("FIMD - Featured Item Message", "FIMD", r => r.FeaturedItemMessage),
        CsFields<IMiscItemGetter>.Flat("DATA - Data", "DATA",
            CsFields<IMiscItemGetter>.Number("Value", null, r => r.Value, RecordField.Value),
            CsFields<IMiscItemGetter>.Float("Weight", null, r => r.Weight, RecordField.Weight)),
        CsFields<IMiscItemGetter>.List("CVPA - Components", "CVPA", r => r.Components,
            CsFields<IMiscItemComponentGetter>.Struct("Component", null, c => c,
                CsFields<IMiscItemComponentGetter>.Link("Component", null, c => c.Component),
                CsFields<IMiscItemComponentGetter>.Number("Count", null, c => c.Count))),
    ];

    private static CsField[] Holotape =>
    [
        CsFields<IHolotapeGetter>.Link("PTRN - Preview Transform", "PTRN", r => r.PreviewTransform),
        CsFields<IHolotapeGetter>.Enum("DNAM - Type", "DNAM", r => r.Data switch
        {
            IHolotapeSoundGetter => 0,
            IHolotapeVoiceGetter => 1,
            IHolotapeProgramGetter => 2,
            IHolotapeTerminalGetter => 3,
            _ => null,
        }, ["Sound", "Voice", "Program", "Terminal"]),
        CsFields<IHolotapeGetter>.Flat("DATA - DATA", "DATA",
            CsFields<IHolotapeGetter>.Number("Value", null, r => r.Value, RecordField.Value),
            CsFields<IHolotapeGetter>.Float("Weight", null, r => r.Weight, RecordField.Weight)),
    ];

    private static CsField[] ObjectMod =>
    [
        CsFields<IAObjectModificationGetter>.Flat("DATA - Data", "DATA",
            CsFields<IAObjectModificationGetter>.Link("Attach Point", null, r => r.AttachPoint),
            CsFields<IAObjectModificationGetter>.Keywords("Attach Parent Slots", null, r => r.AttachParentSlots, Keyword, CsEditKind.AttachParentSlot, c => c.AttachParentSlots)),
        CsFields<IAObjectModificationGetter>.Link("LNAM - Loose Mod", "LNAM", r => r.LooseMod),
    ];

    private static CsField[] Quest =>
    [
        CsFields<IQuestGetter>.Struct("DNAM - General", "DNAM", r => r.Data,
            CsFields<IQuestDataGetter>.Enum("Type", null, d => (int)d.Type, CsFlagNames.QuestTypes)),
        CsFields<IQuestGetter>.Link("XNAM - Quest Completion XP", "XNAM", r => r.QuestCompletionXp),
        CsFields<IQuestGetter>.Text("SNAM - SWF File", "SNAM", r => r.SwfFile),
    ];

    private static CsField[] Weapon =>
    [
        CsFields<IWeaponGetter>.Link("PTRN - Preview Transform", "PTRN", r => r.PreviewTransform),
        CsFields<IWeaponGetter>.Link("ETYP - Equipment Type", "ETYP", r => r.EquipmentType),
        CsFields<IWeaponGetter>.Link("INRD - Instance Naming", "INRD", r => r.InstanceNaming, RecordLink.InstanceNamingRule),
        CsFields<IWeaponGetter>.Keywords("APPR - Attach Parent Slots", "APPR", r => r.AttachParentSlots, Keyword, CsEditKind.AttachParentSlot, c => c.AttachParentSlots),
        ObjectTemplate<IWeaponGetter>(r => r.ObjectTemplates?.Count),
        CsFields<IWeaponGetter>.Flat("DNAM - Data", "DNAM",
            CsFields<IWeaponGetter>.Link("Ammo", null, r => r.Ammo),
            CsFields<IWeaponGetter>.Flags("Flags", null, r => (ulong)r.Flags, CsFlagNames.Weapon),
            CsFields<IWeaponGetter>.Enum("Animation Type", null, r => (int)r.AnimationType, CsFlagNames.AnimationTypes),
            CsFields<IWeaponGetter>.Float("Weight", null, r => r.Weight, RecordField.Weight),
            CsFields<IWeaponGetter>.Number("Value", null, r => r.Value, RecordField.Value)),
    ];

    // as Edits leave the armor's addons
    private static IReadOnlyList<object>? Armatures(object value) => value switch
    {
        CsRecord { Context: var context, Context.Record: IArmorGetter armor } when context.Entries(RecordList.ArmorAddons) is { } addons => Models(armor.Armatures, addons),
        CsRecord { Context.Record: IArmorGetter armor } => armor.Armatures,
        IArmorGetter armor => armor.Armatures,
        _ => null,
    };

    // its own models for the addons it keeps, an added addon in place of a dropped one under that one's index, then any other added
    private static List<object> Models(IReadOnlyList<IArmorAddonModelGetter> own, IReadOnlySet<FormKey> addons)
    {
        var known = own.Select(m => m.ArmorAddon.FormKey).ToHashSet();
        var added = new Queue<FormKey>(addons.Where(a => !known.Contains(a)));
        var models = new List<object>();
        foreach (var model in own)
        {
            if (addons.Contains(model.ArmorAddon.FormKey))
            {
                models.Add(model);
            }
            else if (added.TryDequeue(out var form))
            {
                models.Add(new ArmorAddonModel { AddonIndex = model.AddonIndex, ArmorAddon = new FormLinkNullable<IArmorAddonGetter>(form) });
            }
        }
        models.AddRange(added.Select(form => new ArmorAddonModel { ArmorAddon = new FormLinkNullable<IArmorAddonGetter>(form) }));
        return models;
    }

    // the struct's value is its flags, as Edits leave the record's slots
    private static CsStructField BipedBody<T>(Func<T, BipedObjectFlag?> flags)
        where T : class =>
        new("BOD2 - Biped Body Template", "BOD2", v => v switch
        {
            CsRecord { Context.BipedSlots: { } slots } => (ulong)BipedSlotFlags.Of(slots),
            CsRecord { Context.Record: T t } when flags(t) is { } set => (ulong)set,
            T t when flags(t) is { } set => (ulong)set,
            _ => null,
        }, [new CsFlagsField("First Person Flags", null, v => v as ulong?, CsFlagNames.Biped)]);

    // the struct's value is the count xEdit keeps of a record's object templates, there with them
    private static CsField ObjectTemplate<T>(Func<T, int?> count)
        where T : class =>
        CsFields<T>.Struct("Object Template", "OBTE", t => count(t),
            new CsTextField("OBTE - Count", "OBTE", v => (v as int?)?.ToString(CultureInfo.InvariantCulture)));
}
