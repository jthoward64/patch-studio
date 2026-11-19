// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Core.Export;

internal sealed class Fallout4RecordMutator : IRecordMutator
{
    public bool CanSet(IMajorRecordGetter record, RecordField field) => (record, field) switch
    {
        (IArmorGetter, RecordField.Weight or RecordField.Value or RecordField.ArmorRating) => true,
        (IWeaponGetter, RecordField.Weight or RecordField.Value or RecordField.Damage or RecordField.Speed or RecordField.Reach or RecordField.RangeMin
            or RecordField.RangeMax or RecordField.ActionPointCost or RecordField.CritDamageMult or RecordField.BashDamage) => true,
        (IAmmunitionGetter, RecordField.Weight or RecordField.Value or RecordField.Damage) => true,
        (IIngestibleGetter or IBookGetter or IMiscItemGetter or IKeyGetter, RecordField.Weight or RecordField.Value) => true,
        (ICellGetter, RecordField.WaterHeight) => true,
        // Mutagen cannot read back a boolean global it writes
        (IGlobalFloatGetter or IGlobalIntGetter or IGlobalShortGetter, RecordField.GlobalValue) => true,
        (IPlacedObjectGetter or IPlacedNpcGetter, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale) => true,
        _ => false,
    };

    public void Set(IMajorRecord record, RecordField field, double value)
    {
        switch (record, field)
        {
            case (IPlacedObject placed, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale):
                (placed.Position, placed.Rotation, placed.Scale) = Placed(placed.Position, placed.Rotation, placed.Scale, field, value);
                break;
            case (IPlacedNpc placed, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale):
                (placed.Position, placed.Rotation, placed.Scale) = Placed(placed.Position, placed.Rotation, placed.Scale, field, value);
                break;
            case (IArmor armor, RecordField.Weight):
                armor.Weight = (float)value;
                break;
            case (IArmor armor, RecordField.Value):
                armor.Value = (int)value;
                break;
            case (IArmor armor, RecordField.ArmorRating):
                armor.ArmorRating = (ushort)value;
                break;
            case (IWeapon weapon, RecordField.Weight):
                weapon.Weight = (float)value;
                break;
            case (IWeapon weapon, RecordField.Value):
                weapon.Value = (uint)value;
                break;
            case (IWeapon weapon, RecordField.Damage):
                weapon.BaseDamage = (ushort)value;
                break;
            case (IWeapon weapon, RecordField.Speed):
                weapon.Speed = (float)value;
                break;
            case (IWeapon weapon, RecordField.Reach):
                weapon.Reach = (float)value;
                break;
            case (IWeapon weapon, RecordField.RangeMin):
                weapon.MinRange = (float)value;
                break;
            case (IWeapon weapon, RecordField.RangeMax):
                weapon.MaxRange = (float)value;
                break;
            case (IWeapon weapon, RecordField.ActionPointCost):
                weapon.ActionPointCost = (float)value;
                break;
            case (IWeapon weapon, RecordField.CritDamageMult):
                weapon.CritDamageMult = (float)value;
                break;
            case (IWeapon weapon, RecordField.BashDamage):
                weapon.SecondaryDamage = (float)value;
                break;
            case (IAmmunition ammo, RecordField.Weight):
                ammo.Weight = (float)value;
                break;
            case (IAmmunition ammo, RecordField.Value):
                ammo.Value = (uint)value;
                break;
            case (IAmmunition ammo, RecordField.Damage):
                ammo.Damage = (float)value;
                break;
            case (IIngestible item, RecordField.Weight):
                item.Weight = (float)value;
                break;
            case (IIngestible item, RecordField.Value):
                item.Value = (uint)value;
                break;
            case (IBook item, RecordField.Weight):
                item.Weight = (float)value;
                break;
            case (IBook item, RecordField.Value):
                item.Value = (uint)value;
                break;
            case (IMiscItem item, RecordField.Weight):
                item.Weight = (float)value;
                break;
            case (IMiscItem item, RecordField.Value):
                item.Value = (int)value;
                break;
            case (IKey item, RecordField.Weight):
                item.Weight = (float)value;
                break;
            case (IKey item, RecordField.Value):
                item.Value = (uint)value;
                break;
            case (ICell cell, RecordField.WaterHeight):
                cell.WaterHeight = (float)value;
                break;
            case (IGlobalFloat global, RecordField.GlobalValue):
                global.Data = (float)value;
                break;
            case (IGlobalInt global, RecordField.GlobalValue):
                global.Data = (int)Math.Round(value);
                break;
            case (IGlobalShort global, RecordField.GlobalValue):
                global.Data = (short)Math.Round(value);
                break;

            default:
                throw new NotSupportedException($"{field} on {record.GetType().Name}");
        }
    }

    public bool CanSetFlag(IMajorRecordGetter record, RecordFlagKind flag) => (record, flag) switch
    {
        (IPlacedObjectGetter or IPlacedNpcGetter, RecordFlagKind.InitiallyDisabled) => true,
        (ICellGetter, _) => Enum.TryParse<Cell.Flag>(flag.ToString(), out _),
        _ => false,
    };

    public void SetFlag(IMajorRecord record, RecordFlagKind flag, bool on)
    {
        if (record is IPlacedObject or IPlacedNpc && flag == RecordFlagKind.InitiallyDisabled)
        {
            record.MajorRecordFlagsRaw = on ? record.MajorRecordFlagsRaw | PlacedFlags.InitiallyDisabled : record.MajorRecordFlagsRaw & ~PlacedFlags.InitiallyDisabled;
            return;
        }
        if (record is not ICell cell || !Enum.TryParse<Cell.Flag>(flag.ToString(), out var bit))
        {
            throw new ArgumentException($"{record.GetType().Name} has no {flag}", nameof(flag));
        }
        cell.Flags = on ? cell.Flags | bit : cell.Flags & ~bit;
    }

    public bool HasEntries(IMajorRecordGetter record, Contract.RecordList list) => false;

    public void ChangeEntries(IMajorRecord record, Contract.RecordList list, IReadOnlyList<(FormKey Form, short Rank)> added, IReadOnlyList<FormKey> removed) =>
        throw new ArgumentException($"{record.GetType().Name} has no {list}", nameof(record));

    public bool CanCarry(IMajorRecordGetter record, ObjectModProperty property) => ObjectModPropertyLists.CanCarry(record, property);

    public void ChangeObjectModProperties(IMajorRecord record, IReadOnlyList<ObjectModProperty> removed, IReadOnlyList<ObjectModProperty> added) =>
        ObjectModPropertyLists.Change(record, removed, added);

    public bool HasAttachParentSlots(IMajorRecordGetter record) => record is IWeaponGetter or IArmorGetter or IAObjectModificationGetter;

    public void ChangeAttachParentSlots(IMajorRecord record, IReadOnlyList<FormKey> added, IReadOnlyList<FormKey> removed)
    {
        var slots = record switch
        {
            IWeapon weapon => weapon.AttachParentSlots ??= [],
            IArmor armor => armor.AttachParentSlots ??= [],
            IAObjectModification mod => mod.AttachParentSlots,
            _ => throw new ArgumentException($"{record.GetType().Name} has no attach parent slots", nameof(record)),
        };
        slots.RemoveAll(s => removed.Contains(s.FormKey));
        slots.AddRange(added.Where(a => !slots.Any(s => s.FormKey == a)).Select(a => new FormLink<IKeywordGetter>(a)));
    }

    public bool CanSetLink(IMajorRecordGetter record, RecordLink link) => (record, link) switch
    {
        (IPlacedObjectGetter or IPlacedNpcGetter, RecordLink.BaseObject) => true,
        (ICellGetter, RecordLink.Location or RecordLink.LightingTemplate or RecordLink.ImageSpace or RecordLink.Music or RecordLink.AcousticSpace or RecordLink.EncounterZone or RecordLink.SkyRegion) => true,
        (ILocationGetter, RecordLink.ParentLocation) => true,
        (IWeaponGetter, RecordLink.Ammo or RecordLink.InstanceNamingRule) => true,
        (IArmorGetter, RecordLink.InstanceNamingRule) => true,
        (IAObjectModificationGetter, RecordLink.AttachPoint) => true,
        (IConstructibleObjectGetter, RecordLink.WorkbenchKeyword or RecordLink.CreatedObject) => true,
        (IWeaponGetter, RecordLink.NpcAmmoList) => true,
        _ => false,
    };

    public void SetLink(IMajorRecord record, RecordLink link, FormKey? value)
    {
        switch (record, link)
        {
            case (IPlacedObject placed, RecordLink.BaseObject):
                placed.Base.SetTo(value);
                break;
            case (IPlacedNpc placed, RecordLink.BaseObject):
                placed.Base.SetTo(value);
                break;
            case (ICell cell, RecordLink.Location):
                cell.Location.SetTo(value);
                break;
            case (ICell cell, RecordLink.LightingTemplate):
                cell.LightingTemplate.SetTo(value);
                break;
            case (ICell cell, RecordLink.ImageSpace):
                cell.ImageSpace.SetTo(value);
                break;
            case (ICell cell, RecordLink.Music):
                cell.Music.SetTo(value);
                break;
            case (ICell cell, RecordLink.AcousticSpace):
                cell.AcousticSpace.SetTo(value);
                break;
            case (ICell cell, RecordLink.EncounterZone):
                cell.EncounterZone.SetTo(value);
                break;
            case (ICell cell, RecordLink.SkyRegion):
                cell.SkyAndWeatherFromRegion.SetTo(value);
                break;
            case (ILocation location, RecordLink.ParentLocation):
                location.ParentLocation.SetTo(value);
                break;
            case (IWeapon weapon, RecordLink.Ammo):
                weapon.Ammo.SetTo(value);
                break;
            case (IWeapon weapon, RecordLink.InstanceNamingRule):
                weapon.InstanceNaming.SetTo(value);
                break;
            case (IArmor armor, RecordLink.InstanceNamingRule):
                armor.InstanceNaming.SetTo(value);
                break;
            case (IAObjectModification omod, RecordLink.AttachPoint):
                omod.AttachPoint.SetTo(value);
                break;
            case (IConstructibleObject recipe, RecordLink.WorkbenchKeyword):
                recipe.WorkbenchKeyword.SetTo(value);
                break;
            case (IConstructibleObject recipe, RecordLink.CreatedObject):
                recipe.CreatedObject.SetTo(value);
                break;
            case (IWeapon weapon, RecordLink.NpcAmmoList):
                weapon.NpcAddAmmoList.SetTo(value);
                break;
            default:
                throw new ArgumentException($"{record.GetType().Name} has no {link}", nameof(link));
        }
    }

    public IMajorRecord OverrideNested(IMod patch, IModGetter winner, FormKey key, Type getter) =>
        ((IFallout4ModGetter)winner).ToImmutableLinkCache().ResolveContext(key, getter).GetOrAddAsOverride((IFallout4Mod)patch);

    public bool CanDistributeTo(IMajorRecordGetter record) => record is ILeveledItemGetter or IContainerGetter or IOutfitGetter or INpcGetter;

    public void Distribute(IMajorRecord record, FormKey item, short level, short count)
    {
        switch (record)
        {
            case ILeveledItem list:
                (list.Entries ??= []).Add(new LeveledItemEntry { Data = new LeveledItemEntryData { Level = level, Count = count, Reference = new FormLink<IItemGetter>(item) } });
                break;
            case IContainer container:
                (container.Items ??= []).Add(new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(item), Count = count } });
                break;
            case IOutfit outfit:
                (outfit.Items ??= []).Add(new FormLink<IOutfitTargetGetter>(item));
                break;
            case INpc npc:
                (npc.Items ??= []).Add(new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(item), Count = count } });
                break;
            default:
                throw new NotSupportedException($"Distribution to {record.GetType().Name}");
        }
    }

    public IEnumerable<FormKey> Addons(IMajorRecordGetter record) =>
        record is IArmorGetter armor ? armor.Armatures.Select(a => a.ArmorAddon.FormKey).Where(k => !k.IsNull) : [];

    public void SetBipedSlots(IMajorRecord record, uint flags)
    {
        switch (record)
        {
            case IArmor armor:
                (armor.BipedBodyTemplate ??= new BipedBodyTemplate()).FirstPersonFlags = (BipedObjectFlag)flags;
                break;
            case IArmorAddon addon:
                (addon.BodyTemplate ??= new BodyTemplate()).FirstPersonFlags = (BipedObjectFlag)flags;
                break;
            default:
                throw new NotSupportedException($"Biped slots on {record.GetType().Name}");
        }
    }

    public bool IsFormList(IMajorRecordGetter record) => record is IFormListGetter;

    public void AddToFormList(IMajorRecord record, FormKey item) =>
        ((IFormList)record).Items.Add(new FormLink<IFallout4MajorRecordGetter>(item));

    public FormKey DefineKeyword(IMod patch, string editorId, uint? id)
    {
        var keywords = ((IFallout4Mod)patch).Keywords;
        if (id is null)
        {
            return keywords.AddNew(editorId).FormKey;
        }
        var keyword = keywords.AddNew(new FormKey(patch.ModKey, id.Value));
        keyword.EditorID = editorId;
        return keyword.FormKey;
    }

    public void SetMasters(IMod patch, IEnumerable<ModKey> masters)
    {
        var references = ((IFallout4Mod)patch).ModHeader.MasterReferences;
        references.Clear();
        references.AddRange(masters.Select(m => new MasterReference { Master = m }));
    }

    // one axis of a reference's position or rotation, or its scale, set; the rest kept
    private static (Noggog.P3Float Position, Noggog.P3Float Rotation, float? Scale) Placed(
        Noggog.P3Float position, Noggog.P3Float rotation, float? scale, RecordField field, double value)
    {
        var v = (float)value;
        return field switch
        {
            RecordField.PositionX => (position with { X = v }, rotation, scale),
            RecordField.PositionY => (position with { Y = v }, rotation, scale),
            RecordField.PositionZ => (position with { Z = v }, rotation, scale),
            RecordField.RotationX => (position, rotation with { X = v }, scale),
            RecordField.RotationY => (position, rotation with { Y = v }, scale),
            RecordField.RotationZ => (position, rotation with { Z = v }, scale),
            _ => (position, rotation, v),
        };
    }
}
