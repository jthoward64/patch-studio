// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games.Fallout4;

internal sealed class Fallout4Game : IGame
{
    public GameCategory Category => GameCategory.Fallout4;

    public IRecordReader Reader { get; } = new Fallout4RecordReader();

    public IRecordMutator Mutator { get; } = new Fallout4RecordMutator();

    public INpcAppearance NpcAppearance { get; } = new Fallout4NpcAppearance();

    public IVoiceLines VoiceLines { get; } = new Fallout4VoiceLines();

    public Type Armor => typeof(IArmorGetter);

    public IReadOnlySet<Type> Slotted { get; } = new HashSet<Type> { typeof(IArmorGetter), typeof(IArmorAddonGetter) };

    public IReadOnlySet<Type> Raced => Slotted;

    public IReadOnlySet<Type> PlayableFlagged { get; } = new HashSet<Type>
    {
        typeof(IAmmunitionGetter), typeof(IArmorGetter), typeof(IColorRecordGetter), typeof(IHeadPartGetter), typeof(IPerkGetter), typeof(IRaceGetter), typeof(IWeaponGetter),
    };

    public IReadOnlySet<Type> Typed { get; } = new HashSet<Type> { typeof(IWeaponGetter) };

    public IReadOnlyDictionary<string, Type> Holds { get; } = new Dictionary<string, Type>(StringComparer.Ordinal)
    {
        ["Npc"] = typeof(IItemGetter),
        ["LeveledItem"] = typeof(IItemGetter),
        ["LeveledNpc"] = typeof(INpcSpawnGetter),
        ["Outfit"] = typeof(IOutfitTargetGetter),
        ["Container"] = typeof(IItemGetter),
        ["FormList"] = typeof(IFallout4MajorRecordGetter),
    };

    public IReadOnlyList<Type> PlacedRoots { get; } = [typeof(IPlacedGetter), typeof(IPlacedSimpleGetter)];

    public IReadOnlyList<RecordKind> PlacedReferenceKinds { get; } =
        [new(typeof(IPlacedObjectGetter), PlacedKinds.ObjectReference, null), new(typeof(IPlacedNpcGetter), PlacedKinds.Npc, null)];

    public IReadOnlyList<BipedSlotGroup> SlotGroups { get; } = BipedSlotGroups.Of(
        head: [30, 31, 32, 46, 47, 48, 49, 52],
        torso: [33, 36, 41],
        arms: [34, 35, 37, 38, 42, 43],
        legs: [39, 40, 44, 45],
        pelvis: [],
        accessories: [50, 51, 54, 58]);

    public int ShieldSlot => 59;

    public bool Owns(IMajorRecordGetter record) => record is IFallout4MajorRecordGetter;

    public uint? BipedSlotFlags(IMajorRecordGetter record) => record switch
    {
        IArmorGetter armor => (uint)(armor.BipedBodyTemplate?.FirstPersonFlags ?? 0),
        IArmorAddonGetter addon => (uint)(addon.BodyTemplate?.FirstPersonFlags ?? 0),
        _ => null,
    };

    public bool? Playable(IMajorRecordGetter record) => record switch
    {
        IAmmunitionGetter ammo => !ammo.MajorFlags.HasFlag(Ammunition.MajorFlag.NonPlayable) && !ammo.Flags.HasFlag(Ammunition.Flag.NonPlayable),
        IArmorGetter armor => !armor.MajorFlags.HasFlag(Mutagen.Bethesda.Fallout4.Armor.MajorFlag.NonPlayable),
        IColorRecordGetter color => !color.MajorFlags.HasFlag(ColorRecord.MajorFlag.NonPlayable) && color.Flags.HasFlag(ColorRecord.Flag.Playable),
        IHeadPartGetter part => !part.MajorFlags.HasFlag(HeadPart.MajorFlag.NonPlayable) && part.Flags.HasFlag(HeadPart.Flag.Playable),
        IPerkGetter perk => !perk.MajorFlags.HasFlag(Perk.MajorFlag.NonPlayable) && perk.Playable,
        IRaceGetter race => race.Flags.HasFlag(Race.Flag.Playable),
        IWeaponGetter weapon => !weapon.MajorFlags.HasFlag(Weapon.MajorFlag.NonPlayable),
        _ => null,
    };

    public IMajorRecordGetter WithoutChildren(IMajorRecordGetter record) => Fallout4RecordCopy.WithoutChildren(record);

    public IRecordEffects? Effects(Func<FormKey, IMajorRecordGetter?> resolve) => null;

    public IReadOnlySet<FormKey>? PropertyKeywords(IMajorRecordGetter record) => ObjectModKeywords.Of(record);

    public bool AddPropertyKeyword(IMajorRecord record, FormKey keyword) => ObjectModKeywords.Add(record, keyword);

    public bool RemovePropertyKeyword(IMajorRecord record, FormKey keyword) => ObjectModKeywords.Remove(record, keyword);

    public IReadOnlyDictionary<string, string> ObjectModKinds { get; } = new Dictionary<string, string>
    {
        ["Armor"] = "ArmorModification",
        ["Weapon"] = "WeaponModification",
    };

    public IEnumerable<FormKey>? ObjectModTargetKeywords(IMajorRecordGetter record) =>
        record is IAObjectModificationGetter mod ? mod.TargetOmodKeywords?.Select(k => k.FormKey) : null;

    public Type? ObjectModPropertyIds(string recordType) => recordType switch
    {
        "WeaponModification" => typeof(Weapon.Property),
        "ArmorModification" => typeof(Armor.Property),
        "NpcModification" => typeof(Npc.Property),
        _ => null,
    };
}
