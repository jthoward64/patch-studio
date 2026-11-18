// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Import;

internal sealed class SkyrimRecordReader : IRecordReader
{
    public double? Get(IMajorRecordGetter record, RecordField field) => (record, field) switch
    {
        (IArmorGetter a, RecordField.Weight) => a.Weight,
        (IArmorGetter a, RecordField.Value) => a.Value,
        (IArmorGetter a, RecordField.ArmorRating) => a.ArmorRating,
        (IWeaponGetter w, RecordField.Weight) => w.BasicStats?.Weight,
        (IWeaponGetter w, RecordField.Value) => w.BasicStats?.Value,
        (IWeaponGetter w, RecordField.Damage) => w.BasicStats?.Damage,
        (IWeaponGetter w, RecordField.Speed) => w.Data?.Speed,
        (IWeaponGetter w, RecordField.Reach) => w.Data?.Reach,
        (IWeaponGetter w, RecordField.Stagger) => w.Data?.Stagger,
        (IWeaponGetter w, RecordField.RangeMin) => w.Data?.RangeMin,
        (IWeaponGetter w, RecordField.RangeMax) => w.Data?.RangeMax,
        (IWeaponGetter w, RecordField.CritDamage) => w.Critical?.Damage,
        (IWeaponGetter w, RecordField.CritChanceMult) => w.Critical?.PercentMult,
        (IAmmunitionGetter a, RecordField.Weight) => a.Weight,
        (IAmmunitionGetter a, RecordField.Value) => a.Value,
        (IAmmunitionGetter a, RecordField.Damage) => a.Damage,
        (IIngestibleGetter i, RecordField.Weight) => i.Weight,
        (IIngestibleGetter i, RecordField.Value) => i.Value,
        (IIngredientGetter i, RecordField.Weight) => i.Weight,
        (IIngredientGetter i, RecordField.Value) => i.Value,
        (IBookGetter b, RecordField.Weight) => b.Weight,
        (IBookGetter b, RecordField.Value) => b.Value,
        (IMiscItemGetter m, RecordField.Weight) => m.Weight,
        (IMiscItemGetter m, RecordField.Value) => m.Value,
        (ISoulGemGetter s, RecordField.Weight) => s.Weight,
        (ISoulGemGetter s, RecordField.Value) => s.Value,
        (IKeyGetter k, RecordField.Weight) => k.Weight,
        (IKeyGetter k, RecordField.Value) => k.Value,
        (ICellGetter c, RecordField.WaterHeight) => c.WaterHeight,
        (IGlobalFloatGetter g, RecordField.GlobalValue) => g.Data ?? 0,
        (IGlobalIntGetter g, RecordField.GlobalValue) => g.Data ?? 0,
        (IGlobalShortGetter g, RecordField.GlobalValue) => g.Data ?? 0,
        (IGlobalUnknownGetter g, RecordField.GlobalValue) => g.Data ?? 0,
        (INpcGetter { Configuration.Level: INpcLevelGetter level }, RecordField.Level) => level.Level,
        (IPlacedObjectGetter placed, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale) => Placed(placed.Placement, placed.Scale, field),
        (IPlacedNpcGetter placed, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale) => Placed(placed.Placement, placed.Scale, field),
        _ => null,
    };

    // a reference without a placement is at the origin, and one without a scale at its base's size
    private static double? Placed(IPlacementGetter? placement, float? scale, RecordField field) => field switch
    {
        RecordField.PositionX => placement?.Position.X ?? 0,
        RecordField.PositionY => placement?.Position.Y ?? 0,
        RecordField.PositionZ => placement?.Position.Z ?? 0,
        RecordField.RotationX => placement?.Rotation.X ?? 0,
        RecordField.RotationY => placement?.Rotation.Y ?? 0,
        RecordField.RotationZ => placement?.Rotation.Z ?? 0,
        RecordField.Scale => scale ?? 1,
        _ => null,
    };

    public FormKey? Link(IMajorRecordGetter record, RecordLink link) => (record, link) switch
    {
        (ICellGetter cell, RecordLink.Location) => cell.Location.FormKeyNullable,
        (IPlacedObjectGetter placed, RecordLink.BaseObject) => placed.Base.FormKeyNullable,
        (IPlacedNpcGetter placed, RecordLink.BaseObject) => placed.Base.FormKeyNullable,
        (ICellGetter cell, RecordLink.LightingTemplate) => cell.LightingTemplate.FormKeyNullable,
        (ICellGetter cell, RecordLink.ImageSpace) => cell.ImageSpace.FormKeyNullable,
        (ICellGetter cell, RecordLink.Music) => cell.Music.FormKeyNullable,
        (ICellGetter cell, RecordLink.AcousticSpace) => cell.AcousticSpace.FormKeyNullable,
        (ICellGetter cell, RecordLink.EncounterZone) => cell.EncounterZone.FormKeyNullable,
        (ICellGetter cell, RecordLink.SkyRegion) => cell.SkyAndWeatherFromRegion.FormKeyNullable,
        (ILocationGetter location, RecordLink.ParentLocation) => location.ParentLocation.FormKeyNullable,
        (IConstructibleObjectGetter recipe, RecordLink.WorkbenchKeyword) => recipe.WorkbenchKeyword.FormKeyNullable,
        (IConstructibleObjectGetter recipe, RecordLink.CreatedObject) => recipe.CreatedObject.FormKeyNullable,
        (INpcGetter npc, RecordLink.Race) => npc.Race.FormKeyNullable,
        (INpcGetter npc, RecordLink.Class) => npc.Class.FormKeyNullable,
        (INpcGetter npc, RecordLink.CombatStyle) => npc.CombatStyle.FormKeyNullable,
        (INpcGetter npc, RecordLink.DefaultOutfit) => npc.DefaultOutfit.FormKeyNullable,
        (INpcGetter npc, RecordLink.SleepOutfit) => npc.SleepingOutfit.FormKeyNullable,
        (INpcGetter npc, RecordLink.VoiceType) => npc.Voice.FormKeyNullable,
        (INpcGetter npc, RecordLink.Skin) => npc.WornArmor.FormKeyNullable,
        (INpcGetter npc, RecordLink.Template) => npc.Template.FormKeyNullable,
        (IWorldspaceGetter worldspace, RecordLink.ParentWorldspace) => worldspace.Parent?.Worldspace.FormKeyNullable,
        _ => null,
    };

    // a flag is a cell's when Mutagen's cell flags name it
    public bool? Flag(IMajorRecordGetter record, RecordFlagKind flag) => (record, flag) switch
    {
        (IPlacedObjectGetter or IPlacedNpcGetter, RecordFlagKind.InitiallyDisabled) => (record.MajorRecordFlagsRaw & PlacedFlags.InitiallyDisabled) != 0,
        (ICellGetter cell, _) when Enum.TryParse<Cell.Flag>(flag.ToString(), out var bit) => cell.Flags.HasFlag(bit),
        _ => null,
    };

    public IEnumerable<(FormKey Cell, FormKey Worldspace)> ExteriorCells(IModGetter mod) =>
        mod.EnumerateMajorRecords<IWorldspaceGetter>().SelectMany(w => w.EnumerateMajorRecords<ICellGetter>().Select(c => (c.FormKey, w.FormKey)));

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

    public IReadOnlySet<FormKey>? AttachParentSlots(IMajorRecordGetter record) => null;

    public IReadOnlyList<ObjectModProperty>? ObjectModProperties(IMajorRecordGetter record) => null;

    // Skyrim's condition data has a class per function
    public IReadOnlyList<Contract.RecordCondition>? Conditions(IMajorRecordGetter record) => null;

    public bool HasLink(IMajorRecordGetter record, RecordLink link) => (record, link) switch
    {
        (IConstructibleObjectGetter, RecordLink.CreatedObject) => true,
        (IPlacedObjectGetter or IPlacedNpcGetter, RecordLink.BaseObject)
            or (ICellGetter, RecordLink.Location or RecordLink.LightingTemplate or RecordLink.ImageSpace or RecordLink.Music or RecordLink.AcousticSpace or RecordLink.EncounterZone or RecordLink.SkyRegion) or (ILocationGetter, RecordLink.ParentLocation) or (IConstructibleObjectGetter, RecordLink.WorkbenchKeyword)
            or (INpcGetter, RecordLink.Race or RecordLink.Class or RecordLink.CombatStyle or RecordLink.DefaultOutfit or RecordLink.SleepOutfit or RecordLink.VoiceType
                or RecordLink.Skin or RecordLink.Template) => true,
        (IWorldspaceGetter, RecordLink.ParentWorldspace) => true,
        _ => false,
    };

    public string? Trait(IMajorRecordGetter record, Contract.RecordTrait trait) => (record, trait) switch
    {
        (IArmorGetter { BodyTemplate: { } body }, Contract.RecordTrait.ArmorType) => body.ArmorType.ToString(),
        (IArmorGetter armor, Contract.RecordTrait.Enchanted) => Flag(!armor.ObjectEffect.IsNull),
        (IWeaponGetter weapon, Contract.RecordTrait.Enchanted) => Flag(!weapon.ObjectEffect.IsNull),
        (IArmorGetter armor, Contract.RecordTrait.Templated) => Flag(!armor.TemplateArmor.IsNull),
        (IWeaponGetter weapon, Contract.RecordTrait.Templated) => Flag(!weapon.Template.IsNull),
        (IWeaponGetter { Data: { } data }, Contract.RecordTrait.WeaponAnimation) => data.AnimationType.ToString(),
        (IAmmunitionGetter ammo, Contract.RecordTrait.Bolt) => Flag(!ammo.Flags.HasFlag(Ammunition.Flag.NonBolt)),
        (ICellGetter cell, Contract.RecordTrait.InteriorCell) => Flag(cell.Flags.HasFlag(Cell.Flag.IsInteriorCell)),
        (INpcGetter npc, Contract.RecordTrait.Female) => Flag(npc.Configuration.Flags.HasFlag(NpcConfiguration.Flag.Female)),
        (INpcGetter npc, Contract.RecordTrait.Unique) => Flag(npc.Configuration.Flags.HasFlag(NpcConfiguration.Flag.Unique)),
        (INpcGetter npc, Contract.RecordTrait.Summonable) => Flag(npc.Configuration.Flags.HasFlag(NpcConfiguration.Flag.Summonable)),
        (INpcGetter npc, Contract.RecordTrait.PcLevelMult) => Flag(npc.Configuration.Level is IPcLevelMultGetter),
        (IRaceGetter race, Contract.RecordTrait.Child) => Flag(race.Flags.HasFlag(Race.Flag.Child)),
        _ => null,
    };

    public IReadOnlySet<FormKey>? Entries(IMajorRecordGetter record, Contract.RecordList list) => (record, list) switch
    {
        (INpcGetter npc, Contract.RecordList.Factions) => Set(npc.Factions.Select(f => f.Faction.FormKey)),
        (INpcGetter npc, Contract.RecordList.Spells) => Set((npc.ActorEffect ?? []).Select(s => s.FormKey)),
        (INpcGetter npc, Contract.RecordList.Perks) => Set((npc.Perks ?? []).Select(p => p.Perk.FormKey)),
        (INpcGetter npc, Contract.RecordList.Packages) => Set(npc.Packages.Select(p => p.FormKey)),
        (ICellGetter cell, Contract.RecordList.Regions) => Set((cell.Regions ?? []).Select(r => r.FormKey)),
        _ => null,
    };

    private static string Flag(bool value) => value ? "true" : "false";

    private static HashSet<FormKey> Set(IEnumerable<FormKey> forms) => [.. forms];

    public IReadOnlyList<(FormKey Item, short Level, short Count)> Contents(IMajorRecordGetter record) => record switch
    {
        ILeveledItemGetter list => [.. (list.Entries ?? []).Select(e => e.Data).OfType<ILeveledItemEntryDataGetter>().Select(d => (d.Reference.FormKey, d.Level, d.Count))],
        IContainerGetter container => [.. (container.Items ?? []).Select(e => (e.Item.Item.FormKey, (short)1, (short)e.Item.Count))],
        IOutfitGetter outfit => [.. (outfit.Items ?? []).Select(i => (i.FormKey, (short)1, (short)1))],
        INpcGetter npc => [.. (npc.Items ?? []).Select(e => (e.Item.Item.FormKey, (short)1, (short)e.Item.Count))],
        _ => [],
    };

    public IReadOnlyList<FormKey> FormListItems(IMajorRecordGetter record) =>
        record is IFormListGetter list ? [.. list.Items.Select(i => i.FormKey)] : [];

    public string? Type(IMajorRecordGetter record) => record switch
    {
        IArmorGetter { BodyTemplate: { } body } => ItemTypes.Name(body.ArmorType),
        IWeaponGetter { Data: { } data } => ItemTypes.Name(data.AnimationType),
        _ => null,
    };

    public IReadOnlyList<FormKey> Addons(IMajorRecordGetter record) =>
        record is IArmorGetter armor ? [.. armor.Armature.Select(a => a.FormKey)] : [];

    public IReadOnlySet<FormKey> Races(IMajorRecordGetter record) =>
        record is IArmorAddonGetter addon ? addon.AdditionalRaces.Select(r => r.FormKey).Append(addon.Race.FormKey).Where(r => !r.IsNull).ToHashSet() : [];

    public string? Meshes(IMajorRecordGetter record, bool textures) => record switch
    {
        IArmorAddonGetter a => MeshKey.Of(
            [.. Models(a.WorldModel), .. Models(a.FirstPersonModel)],
            textures ? [.. Overrides(a.WorldModel), .. Overrides(a.FirstPersonModel), .. Forms(a.TextureSwapList), .. Forms(a.SkinTexture)] : []),
        IArmorGetter => null,
        IModeledGetter { Model: { } model } => MeshKey.Of([Path(model)], textures ? Overrides(model) : []),
        _ => null,
    };

    private static string? Path(IModelGetter? model) => model?.File.DataRelativePath.Path;

    private static IEnumerable<string?> Models(IGenderedItemGetter<IModelGetter?>? models) => [Path(models?.Male), Path(models?.Female)];

    private static IEnumerable<string> Overrides(IGenderedItemGetter<IModelGetter?>? models) => [.. Overrides(models?.Male), .. Overrides(models?.Female)];

    private static IEnumerable<string> Overrides(IModelGetter? model) =>
        model?.AlternateTextures?.Select(t => $"{Path(model)}>{t.Name}:{t.Index}:{t.NewTexture.FormKey}") ?? [];

    private static IEnumerable<string> Forms<T>(IGenderedItemGetter<IFormLinkNullableGetter<T>>? forms) where T : class, Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter =>
        forms is null ? [] : new[] { forms.Male, forms.Female }.Where(f => !f.IsNull).Select(f => f.FormKey.ToString());
}
