// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Import;
using PatchStudio.Core.Records;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Core.Games.Fallout4;

internal sealed class Fallout4RecordReader : IRecordReader
{
    public string? Name(IMajorRecordGetter record) => record is ILeveledItemGetter list ? list.OverrideName?.String : RecordNames.Read(record);

    public double? Get(IMajorRecordGetter record, RecordField field) => Fallout4Fields.Table.Get(record, field);

    public double Stored(IMajorRecordGetter record, RecordField field, double value) => Fallout4Fields.Table.Stored(record, field, value);

    public FormKey? Link(IMajorRecordGetter record, RecordLink link) => Fallout4Links.Table.Form(record, link);

    public bool HasLink(IMajorRecordGetter record, RecordLink link) => Fallout4Links.Table.Has(record, link);

    public bool? Flag(IMajorRecordGetter record, RecordFlagKind flag) => Fallout4Flags.Table.Get(record, flag);

    public IEnumerable<(FormKey Cell, FormKey Worldspace)> ExteriorCells(IModGetter mod) =>
        mod.EnumerateMajorRecords<IWorldspaceGetter>().SelectMany(w => w.EnumerateMajorRecords<ICellGetter>().Select(c => (c.FormKey, w.FormKey)));

    public bool HasPrecombines => true;

    public Precombines? Precombines(IMajorRecordGetter record) =>
        record is ICellGetter { PreCombinedFilesTimestamp: { } date and > 0, CombinedMeshReferences: { Count: > 0 } references }
            ? new Precombines(date, references.Select(r => r.Reference.FormKey).ToHashSet()) : null;

    // a cell whose previs alone was built keeps the older date of its meshes
    public IReadOnlyCollection<FormKey> CombinedCells(Stream plugin, ModKey name)
    {
        using var mod = Fallout4Mod.CreateFromBinaryOverlay(plugin, Fallout4Release.Fallout4, name);
        return [.. mod.EnumerateMajorRecords<ICellGetter>().Where(c => c.PreCombinedFilesTimestamp is { } date and > 0 && date == c.PreVisFilesTimestamp).Select(c => c.FormKey)];
    }

    public IEnumerable<PlacedReference> PlacedReferences(IModGetter mod)
    {
        foreach (var cell in mod.EnumerateMajorRecords<ICellGetter>())
        {
            foreach (var placed in cell.Persistent.Concat(cell.Temporary))
            {
                switch (placed)
                {
                    case IPlacedObjectGetter reference:
                        yield return new PlacedReference(reference.FormKey, reference.Base.FormKey, cell.FormKey, PlacedKinds.ObjectReference);
                        break;
                    case IPlacedNpcGetter reference:
                        yield return new PlacedReference(reference.FormKey, reference.Base.FormKey, cell.FormKey, PlacedKinds.Npc);
                        break;
                    default:
                        break;
                }
            }
        }
    }

    public IReadOnlySet<FormKey>? Entries(IMajorRecordGetter record, Contract.RecordList list) => (record, list) switch
    {
        (INpcGetter npc, Contract.RecordList.Factions) => Set(npc.Factions.Select(f => f.Faction.FormKey)),
        (INpcGetter npc, Contract.RecordList.Spells) => Set((npc.ActorEffect ?? []).Select(s => s.FormKey)),
        (INpcGetter npc, Contract.RecordList.Perks) => Set((npc.Perks ?? []).Select(p => p.Perk.FormKey)),
        (INpcGetter npc, Contract.RecordList.Packages) => Set(npc.Packages.Select(p => p.FormKey)),
        (IRaceGetter race, Contract.RecordList.Spells) => Set((race.ActorEffect ?? []).Select(s => s.FormKey)),
        (IConstructibleObjectGetter recipe, Contract.RecordList.Categories) => Set((recipe.Categories ?? []).Select(c => c.FormKey)),
        (IArmorGetter armor, Contract.RecordList.ArmorAddons) => Set(armor.Armatures.Select(a => a.ArmorAddon.FormKey)),
        (IArmorAddonGetter addon, Contract.RecordList.Races) => Set(addon.AdditionalRaces.Select(r => r.FormKey)),
        (_, Contract.RecordList.Effects) => Effects(record) is { } effects ? Set(effects.Select(e => e.Effect).OfType<FormKey>()) : null,
        _ => null,
    };

    private static HashSet<FormKey> Set(IEnumerable<FormKey> forms) => [.. forms];

    public IReadOnlyList<Contract.RecordEffect>? Effects(IMajorRecordGetter record) => Fallout4EffectLists.Of(record);

    public IReadOnlyList<ObjectModProperty>? ObjectModProperties(IMajorRecordGetter record) => ObjectModPropertyLists.Of(record);

    public IReadOnlyList<Contract.RecordCondition>? Conditions(IMajorRecordGetter record) => Fallout4Recipes.Conditions(record);

    public IReadOnlyList<Contract.RecordIngredient>? Ingredients(IMajorRecordGetter record) => Fallout4Recipes.Ingredients(record);

    public IReadOnlySet<FormKey>? AttachParentSlots(IMajorRecordGetter record) => record switch
    {
        IWeaponGetter weapon => Slots(weapon.AttachParentSlots),
        IArmorGetter armor => Slots(armor.AttachParentSlots),
        IAObjectModificationGetter mod => Slots(mod.AttachParentSlots),
        _ => null,
    };

    private static HashSet<FormKey> Slots(IReadOnlyList<IFormLinkGetter<IKeywordGetter>>? slots) => slots?.Select(s => s.FormKey).ToHashSet() ?? [];

    public string? Trait(IMajorRecordGetter record, Contract.RecordTrait trait) => (record, trait) switch
    {
        (_, Contract.RecordTrait.Description) => Fallout4Descriptions.Of(record),
        (INpcGetter npc, Contract.RecordTrait.Female) => Flag(npc.Flags.HasFlag(Npc.Flag.Female)),
        (INpcGetter npc, Contract.RecordTrait.Unique) => Flag(npc.Flags.HasFlag(Npc.Flag.Unique)),
        (INpcGetter npc, Contract.RecordTrait.Summonable) => Flag(npc.Flags.HasFlag(Npc.Flag.Summonable)),
        (IRaceGetter race, Contract.RecordTrait.Child) => Flag(race.Flags.HasFlag(Race.Flag.Child)),
        (IModeledGetter { Model: { } model }, Contract.RecordTrait.Model) => model.File,
        _ => null,
    };

    public IReadOnlyDictionary<FormKey, int>? FactionRanks(IMajorRecordGetter record) =>
        record is INpcGetter npc ? npc.Factions.GroupBy(f => f.Faction.FormKey).ToDictionary(g => g.Key, g => (int)g.First().Rank) : null;

    private static string Flag(bool value) => value ? "true" : "false";

    public IReadOnlyList<(FormKey Item, short Level, int Count)> Contents(IMajorRecordGetter record) => record switch
    {
        ILeveledItemGetter list => [.. (list.Entries ?? []).Select(e => e.Data).OfType<ILeveledItemEntryDataGetter>().Select(d => (d.Reference.FormKey, d.Level, (int)d.Count))],
        ILeveledNpcGetter list => [.. (list.Entries ?? []).Select(e => e.Data).OfType<ILeveledNpcEntryDataGetter>().Select(d => (d.Reference.FormKey, d.Level, (int)d.Count))],
        IContainerGetter container => [.. (container.Items ?? []).Select(e => (e.Item.Item.FormKey, (short)1, e.Item.Count))],
        IOutfitGetter outfit => [.. (outfit.Items ?? []).Select(i => (i.FormKey, (short)1, 1))],
        INpcGetter npc => [.. (npc.Items ?? []).Select(e => (e.Item.Item.FormKey, (short)1, e.Item.Count))],
        _ => [],
    };

    public IReadOnlyList<FormKey> FormListItems(IMajorRecordGetter record) =>
        record is IFormListGetter list ? [.. list.Items.Select(i => i.FormKey)] : [];

    public IReadOnlyList<IReadOnlyList<Contract.NamingRuleName>>? NamingRuleSets(IMajorRecordGetter record) =>
        record is IInstanceNamingRulesGetter rules
            ? [
                .. rules.RuleSets.Select(set => (IReadOnlyList<Contract.NamingRuleName>)
                    [.. (set.Names ?? []).Select(n => new Contract.NamingRuleName(n.Name?.String ?? "", [.. (n.Keywords ?? []).Select(k => new Contract.Edits.KeywordForm(k.FormKey))]))]),
            ]
            : null;

    public string? Type(IMajorRecordGetter record) => record switch
    {
        IWeaponGetter weapon => weapon.AnimationType.ToString(),
        IKeywordGetter keyword => keyword.Type?.ToString(),
        _ => null,
    };

    public IReadOnlyList<FormKey> Addons(IMajorRecordGetter record) =>
        record is IArmorGetter armor ? [.. armor.Armatures.Select(a => a.ArmorAddon.FormKey)] : [];

    public FormKey? Template(IMajorRecordGetter record) => record is IArmorGetter { TemplateArmor.IsNull: false } armor ? armor.TemplateArmor.FormKey : null;

    public IReadOnlyList<string> WorldModels(IMajorRecordGetter record) =>
        record is IArmorAddonGetter addon ? [.. Models(addon.WorldModel).OfType<string>().Where(m => m.Length > 0)] : [];

    public IReadOnlySet<FormKey> Races(IMajorRecordGetter record) =>
        record is IArmorAddonGetter addon ? addon.AdditionalRaces.Select(r => r.FormKey).Append(addon.Race.FormKey).Where(r => !r.IsNull).ToHashSet() : [];

    public string? Meshes(IMajorRecordGetter record, bool textures) => record switch
    {
        IArmorAddonGetter a => MeshKey.Of(
            [.. Models(a.WorldModel), .. Models(a.FirstPersonModel)],
            textures ? [.. Overrides(a.WorldModel), .. Overrides(a.FirstPersonModel), .. Forms(a.TextureSwapList), .. Forms(a.SkinTexture)] : []),
        IArmorGetter => null,
        IModeledGetter { Model: { } model } => MeshKey.Of([model.File], textures ? Overrides(model) : []),
        _ => null,
    };

    private static IEnumerable<string?> Models(IGenderedItemGetter<IModelGetter?>? models) => [models?.Male?.File, models?.Female?.File];

    private static IEnumerable<string> Overrides(IGenderedItemGetter<IModelGetter?>? models) => [.. Overrides(models?.Male), .. Overrides(models?.Female)];

    private static IEnumerable<string> Overrides(IModelGetter? model) => model is null ? [] :
    [
        .. model.MaterialSwap.IsNull ? Array.Empty<string>() : [$"{model.File}>{model.MaterialSwap.FormKey}"],
        .. model.ColorRemappingIndex is { } color ? [$"{model.File}>color:{color.ToString(System.Globalization.CultureInfo.InvariantCulture)}"] : Array.Empty<string>(),
    ];

    private static IEnumerable<string> Forms<T>(IGenderedItemGetter<IFormLinkNullableGetter<T>>? forms) where T : class, Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter =>
        forms is null ? [] : new[] { forms.Male, forms.Female }.Where(f => !f.IsNull).Select(f => f.FormKey.ToString());
}
