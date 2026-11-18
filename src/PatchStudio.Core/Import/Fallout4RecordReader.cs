// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Core.Import;

internal sealed class Fallout4RecordReader : IRecordReader
{
    public double? Get(IMajorRecordGetter record, RecordField field) => (record, field) switch
    {
        (IArmorGetter a, RecordField.Weight) => a.Weight,
        (IArmorGetter a, RecordField.Value) => a.Value,
        (IArmorGetter a, RecordField.ArmorRating) => a.ArmorRating,
        (IWeaponGetter w, RecordField.Weight) => w.Weight,
        (IWeaponGetter w, RecordField.Value) => w.Value,
        (IWeaponGetter w, RecordField.Damage) => w.BaseDamage,
        (IWeaponGetter w, RecordField.Speed) => w.Speed,
        (IWeaponGetter w, RecordField.Reach) => w.Reach,
        (IWeaponGetter w, RecordField.RangeMin) => w.MinRange,
        (IWeaponGetter w, RecordField.RangeMax) => w.MaxRange,
        (IWeaponGetter w, RecordField.ActionPointCost) => w.ActionPointCost,
        (IWeaponGetter w, RecordField.CritDamageMult) => w.CritDamageMult,
        (IWeaponGetter w, RecordField.BashDamage) => w.SecondaryDamage,
        (IAmmunitionGetter a, RecordField.Weight) => a.Weight,
        (IAmmunitionGetter a, RecordField.Value) => a.Value,
        (IAmmunitionGetter a, RecordField.Damage) => a.Damage,
        (IIngestibleGetter i, RecordField.Weight) => i.Weight,
        (IIngestibleGetter i, RecordField.Value) => i.Value,
        (IBookGetter b, RecordField.Weight) => b.Weight,
        (IBookGetter b, RecordField.Value) => b.Value,
        (IMiscItemGetter m, RecordField.Weight) => m.Weight,
        (IMiscItemGetter m, RecordField.Value) => m.Value,
        (IKeyGetter k, RecordField.Weight) => k.Weight,
        (IKeyGetter k, RecordField.Value) => k.Value,
        (ICellGetter c, RecordField.WaterHeight) => c.WaterHeight,
        (IGlobalFloatGetter g, RecordField.GlobalValue) => g.Data ?? 0,
        (IGlobalIntGetter g, RecordField.GlobalValue) => g.Data ?? 0,
        (IGlobalShortGetter g, RecordField.GlobalValue) => g.Data ?? 0,
        (IPlacedObjectGetter placed, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale) => Placed(placed.Position, placed.Rotation, placed.Scale, field),
        (IPlacedNpcGetter placed, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale) => Placed(placed.Position, placed.Rotation, placed.Scale, field),
        _ => null,
    };

    // a reference without a scale is at its base's size
    private static double? Placed(Noggog.P3Float position, Noggog.P3Float rotation, float? scale, RecordField field) => field switch
    {
        RecordField.PositionX => position.X,
        RecordField.PositionY => position.Y,
        RecordField.PositionZ => position.Z,
        RecordField.RotationX => rotation.X,
        RecordField.RotationY => rotation.Y,
        RecordField.RotationZ => rotation.Z,
        RecordField.Scale => scale ?? 1,
        _ => null,
    };

    // the traits are Skyrim's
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
        (IWeaponGetter weapon, RecordLink.Ammo) => weapon.Ammo.FormKeyNullable,
        (IAObjectModificationGetter omod, RecordLink.AttachPoint) => omod.AttachPoint.FormKeyNullable,
        (IWeaponGetter weapon, RecordLink.InstanceNamingRule) => weapon.InstanceNaming.FormKeyNullable,
        (IArmorGetter armor, RecordLink.InstanceNamingRule) => armor.InstanceNaming.FormKeyNullable,
        (IConstructibleObjectGetter recipe, RecordLink.WorkbenchKeyword) => recipe.WorkbenchKeyword.FormKeyNullable,
        (IConstructibleObjectGetter recipe, RecordLink.CreatedObject) => recipe.CreatedObject.FormKeyNullable,
        (IWeaponGetter weapon, RecordLink.NpcAmmoList) => weapon.NpcAddAmmoList.FormKeyNullable,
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

    public IReadOnlySet<FormKey>? Entries(IMajorRecordGetter record, Contract.RecordList list) => null;

    public IReadOnlyList<ObjectModProperty>? ObjectModProperties(IMajorRecordGetter record) => ObjectModPropertyLists.Of(record);

    public IReadOnlyList<Contract.RecordCondition>? Conditions(IMajorRecordGetter record) => record switch
    {
        IConstructibleObjectGetter recipe => [.. recipe.Conditions.Select(Condition)],
        _ => null,
    };

    private static Contract.RecordCondition Condition(IConditionGetter condition) => new(
        condition.Data is IFunctionConditionDataGetter function ? function.Function.ToString() : condition.Data.GetType().Name,
        condition.Data is IFunctionConditionDataGetter { ParameterOneRecord.IsNull: false } named ? named.ParameterOneRecord.FormKey : null,
        condition.CompareOperator.ToString(),
        condition is IConditionFloatGetter compared ? compared.ComparisonValue : null);

    public IReadOnlySet<FormKey>? AttachParentSlots(IMajorRecordGetter record) => record switch
    {
        IWeaponGetter weapon => Slots(weapon.AttachParentSlots),
        IArmorGetter armor => Slots(armor.AttachParentSlots),
        IAObjectModificationGetter mod => Slots(mod.AttachParentSlots),
        _ => null,
    };

    private static HashSet<FormKey> Slots(IReadOnlyList<IFormLinkGetter<IKeywordGetter>>? slots) => slots?.Select(s => s.FormKey).ToHashSet() ?? [];

    public bool HasLink(IMajorRecordGetter record, RecordLink link) => (record, link) switch
    {
        (IPlacedObjectGetter or IPlacedNpcGetter, RecordLink.BaseObject) or (ICellGetter, RecordLink.Location or RecordLink.LightingTemplate or RecordLink.ImageSpace or RecordLink.Music or RecordLink.AcousticSpace or RecordLink.EncounterZone or RecordLink.SkyRegion) or (ILocationGetter, RecordLink.ParentLocation) or (IWeaponGetter, RecordLink.Ammo or RecordLink.InstanceNamingRule)
            or (IArmorGetter, RecordLink.InstanceNamingRule) or (IAObjectModificationGetter, RecordLink.AttachPoint) or (IConstructibleObjectGetter, RecordLink.WorkbenchKeyword) => true,
        (IWorldspaceGetter, RecordLink.ParentWorldspace) => true,
        (IConstructibleObjectGetter, RecordLink.CreatedObject) or (IWeaponGetter, RecordLink.NpcAmmoList) => true,
        _ => false,
    };

    public string? Trait(IMajorRecordGetter record, Contract.RecordTrait trait) => null;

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
        IWeaponGetter weapon => ItemTypes.Name(weapon.AnimationType),
        IKeywordGetter keyword => keyword.Type?.ToString(),
        _ => null,
    };

    public IReadOnlyList<FormKey> Addons(IMajorRecordGetter record) =>
        record is IArmorGetter armor ? [.. armor.Armatures.Select(a => a.ArmorAddon.FormKey)] : [];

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
