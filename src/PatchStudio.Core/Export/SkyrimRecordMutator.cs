// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Export;

internal sealed class SkyrimRecordMutator : IRecordMutator
{
    public bool CanSet(IMajorRecordGetter record, RecordField field) => (record, field) switch
    {
        (IArmorGetter, RecordField.Weight or RecordField.Value or RecordField.ArmorRating) => true,
        (IWeaponGetter, RecordField.Weight or RecordField.Value or RecordField.Damage or RecordField.Speed or RecordField.Reach or RecordField.Stagger
            or RecordField.RangeMin or RecordField.RangeMax or RecordField.CritDamage or RecordField.CritChanceMult) => true,
        (IAmmunitionGetter, RecordField.Weight or RecordField.Value or RecordField.Damage) => true,
        (IIngestibleGetter or IIngredientGetter or IBookGetter or IMiscItemGetter or ISoulGemGetter or IKeyGetter, RecordField.Weight or RecordField.Value) => true,
        (ICellGetter, RecordField.WaterHeight) => true,
        (IGlobalGetter, RecordField.GlobalValue) => true,
        (IPlacedObjectGetter or IPlacedNpcGetter, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale) => true,
        _ => false,
    };

    public void Set(IMajorRecord record, RecordField field, double value)
    {
        switch (record, field)
        {
            case (IPlacedObject placed, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale):
                placed.Scale = Placed(placed.Placement ??= new Placement(), placed.Scale, field, value);
                break;
            case (IPlacedNpc placed, RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale):
                placed.Scale = Placed(placed.Placement ??= new Placement(), placed.Scale, field, value);
                break;
            case (IArmor armor, RecordField.Weight):
                armor.Weight = (float)value;
                break;
            case (IArmor armor, RecordField.Value):
                armor.Value = (uint)value;
                break;
            case (IArmor armor, RecordField.ArmorRating):
                armor.ArmorRating = (float)value;
                break;
            case (IWeapon weapon, RecordField.Weight or RecordField.Value or RecordField.Damage):
                weapon.BasicStats ??= new WeaponBasicStats();
                _ = field switch
                {
                    RecordField.Weight => weapon.BasicStats.Weight = (float)value,
                    RecordField.Value => weapon.BasicStats.Value = (uint)value,
                    _ => weapon.BasicStats.Damage = (ushort)value,
                };
                break;
            case (IWeapon weapon, RecordField.CritDamage):
                weapon.Critical ??= new CriticalData();
                weapon.Critical.Damage = (ushort)value;
                break;
            case (IWeapon weapon, RecordField.CritChanceMult):
                weapon.Critical ??= new CriticalData();
                weapon.Critical.PercentMult = (float)value;
                break;
            case (IWeapon weapon, RecordField.Speed or RecordField.Reach or RecordField.Stagger or RecordField.RangeMin or RecordField.RangeMax):
                weapon.Data ??= new WeaponData();
                _ = field switch
                {
                    RecordField.Speed => weapon.Data.Speed = (float)value,
                    RecordField.Reach => weapon.Data.Reach = (float)value,
                    RecordField.Stagger => weapon.Data.Stagger = (float)value,
                    RecordField.RangeMin => weapon.Data.RangeMin = (float)value,
                    _ => weapon.Data.RangeMax = (float)value,
                };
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
            case (IIngredient item, RecordField.Weight):
                item.Weight = (float)value;
                break;
            case (IIngredient item, RecordField.Value):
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
                item.Value = (uint)value;
                break;
            case (ISoulGem item, RecordField.Weight):
                item.Weight = (float)value;
                break;
            case (ISoulGem item, RecordField.Value):
                item.Value = (uint)value;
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
            case (IGlobalUnknown global, RecordField.GlobalValue):
                global.Data = (float)value;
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

    public bool HasAttachParentSlots(IMajorRecordGetter record) => false;

    public bool CanCarry(IMajorRecordGetter record, ObjectModProperty property) => false;

    public void ChangeObjectModProperties(IMajorRecord record, IReadOnlyList<ObjectModProperty> removed, IReadOnlyList<ObjectModProperty> added) =>
        throw new ArgumentException($"{record.GetType().Name} has no object mod properties", nameof(record));

    public bool HasEntries(IMajorRecordGetter record, Contract.RecordList list) => record is INpcGetter && list != Contract.RecordList.Regions;

    public void ChangeEntries(IMajorRecord record, Contract.RecordList list, IReadOnlyList<(FormKey Form, short Rank)> added, IReadOnlyList<FormKey> removed)
    {
        if (record is not INpc npc)
        {
            throw new ArgumentException($"{record.GetType().Name} has no {list}", nameof(record));
        }
        switch (list)
        {
            case Contract.RecordList.Factions:
                npc.Factions.RemoveAll(f => removed.Contains(f.Faction.FormKey));
                npc.Factions.AddRange(added.Select(a => new RankPlacement { Faction = new FormLink<IFactionGetter>(a.Form), Rank = (sbyte)Math.Clamp((int)a.Rank, 0, sbyte.MaxValue) }));
                break;
            case Contract.RecordList.Spells:
                npc.ActorEffect ??= [];
                npc.ActorEffect.RemoveAll(s => removed.Contains(s.FormKey));
                npc.ActorEffect.AddRange(added.Select(a => new FormLink<ISpellRecordGetter>(a.Form)));
                break;
            case Contract.RecordList.Perks:
                npc.Perks ??= [];
                npc.Perks.RemoveAll(p => removed.Contains(p.Perk.FormKey));
                // a perk without a rank is taken at rank 1, as the game and SPID give it
                npc.Perks.AddRange(added.Select(a => new PerkPlacement { Perk = new FormLink<IPerkGetter>(a.Form), Rank = (byte)Math.Clamp((int)a.Rank, 1, byte.MaxValue) }));
                break;
            case Contract.RecordList.Packages:
                npc.Packages.RemoveAll(p => removed.Contains(p.FormKey));
                npc.Packages.AddRange(added.Select(a => new FormLink<IPackageGetter>(a.Form)));
                break;
            case Contract.RecordList.Regions:
            default:
                throw new ArgumentOutOfRangeException(nameof(list), list, null);
        }
    }

    public void ChangeAttachParentSlots(IMajorRecord record, IReadOnlyList<FormKey> added, IReadOnlyList<FormKey> removed) =>
        throw new ArgumentException($"{record.GetType().Name} has no attach parent slots", nameof(record));

    public bool CanSetLink(IMajorRecordGetter record, RecordLink link) => (record, link) switch
    {
        (IPlacedObjectGetter or IPlacedNpcGetter, RecordLink.BaseObject) => true,
        (ICellGetter, RecordLink.Location or RecordLink.LightingTemplate or RecordLink.ImageSpace or RecordLink.Music or RecordLink.AcousticSpace or RecordLink.EncounterZone or RecordLink.SkyRegion) => true,
        (ILocationGetter, RecordLink.ParentLocation) => true,
        (IConstructibleObjectGetter, RecordLink.WorkbenchKeyword or RecordLink.CreatedObject) => true,
        (INpcGetter, RecordLink.Race or RecordLink.Class or RecordLink.CombatStyle or RecordLink.DefaultOutfit or RecordLink.SleepOutfit or RecordLink.VoiceType
            or RecordLink.Skin or RecordLink.Template) => true,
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
            case (IConstructibleObject recipe, RecordLink.WorkbenchKeyword):
                recipe.WorkbenchKeyword.SetTo(value);
                break;
            case (IConstructibleObject recipe, RecordLink.CreatedObject):
                recipe.CreatedObject.SetTo(value);
                break;
            case (INpc npc, RecordLink.Race):
                npc.Race.SetTo(value ?? FormKey.Null);
                break;
            case (INpc npc, RecordLink.Class):
                npc.Class.SetTo(value ?? FormKey.Null);
                break;
            case (INpc npc, RecordLink.CombatStyle):
                npc.CombatStyle.SetTo(value);
                break;
            case (INpc npc, RecordLink.DefaultOutfit):
                npc.DefaultOutfit.SetTo(value);
                break;
            case (INpc npc, RecordLink.SleepOutfit):
                npc.SleepingOutfit.SetTo(value);
                break;
            case (INpc npc, RecordLink.VoiceType):
                npc.Voice.SetTo(value);
                break;
            case (INpc npc, RecordLink.Skin):
                npc.WornArmor.SetTo(value);
                break;
            case (INpc npc, RecordLink.Template):
                npc.Template.SetTo(value);
                break;
            default:
                throw new ArgumentException($"{record.GetType().Name} has no {link}", nameof(link));
        }
    }

    public IMajorRecord OverrideNested(IMod patch, IModGetter winner, FormKey key, Type getter) =>
        ((ISkyrimModGetter)winner).ToImmutableLinkCache().ResolveContext(key, getter).GetOrAddAsOverride((ISkyrimMod)patch);

    public bool CanDistributeTo(IMajorRecordGetter record) => record is ILeveledItemGetter or IContainerGetter or IOutfitGetter or INpcGetter;

    public void Distribute(IMajorRecord record, FormKey item, short level, short count)
    {
        switch (record)
        {
            case ILeveledItem list:
                (list.Entries ??= []).Add(new LeveledItemEntry
                {
                    Data = new LeveledItemEntryData { Level = level, Count = count, Reference = new FormLink<IItemGetter>(item) },
                });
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

    public IEnumerable<FormKey> Addons(IMajorRecordGetter record) => record is IArmorGetter armor ? armor.Armature.Select(a => a.FormKey) : [];

    public void SetBipedSlots(IMajorRecord record, uint flags)
    {
        switch (record)
        {
            case IArmor armor:
                (armor.BodyTemplate ??= new BodyTemplate()).FirstPersonFlags = (BipedObjectFlag)flags;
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
        ((IFormList)record).Items.Add(new FormLink<ISkyrimMajorRecordGetter>(item));

    public FormKey DefineKeyword(IMod patch, string editorId, uint? id)
    {
        var keywords = ((ISkyrimMod)patch).Keywords;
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
        var references = ((ISkyrimMod)patch).ModHeader.MasterReferences;
        references.Clear();
        references.AddRange(masters.Select(m => new MasterReference { Master = m }));
    }

    // sets one axis of a reference's position or rotation, keeping the others; returns its scale, set when the field is the scale
    private static float? Placed(Placement placement, float? scale, RecordField field, double value)
    {
        var v = (float)value;
        var (position, rotation) = (placement.Position, placement.Rotation);
        placement.Position = field switch
        {
            RecordField.PositionX => position with { X = v },
            RecordField.PositionY => position with { Y = v },
            RecordField.PositionZ => position with { Z = v },
            _ => position,
        };
        placement.Rotation = field switch
        {
            RecordField.RotationX => rotation with { X = v },
            RecordField.RotationY => rotation with { Y = v },
            RecordField.RotationZ => rotation with { Z = v },
            _ => rotation,
        };
        return field == RecordField.Scale ? v : scale;
    }
}
