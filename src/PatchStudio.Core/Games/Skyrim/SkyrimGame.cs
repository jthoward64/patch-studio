// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Games.Skyrim;

internal sealed class SkyrimGame : IGame
{
    public GameCategory Category => GameCategory.Skyrim;

    public IRecordReader Reader { get; } = new SkyrimRecordReader();

    public IRecordMutator Mutator { get; } = new SkyrimRecordMutator();

    public Type Armor => typeof(IArmorGetter);

    public IReadOnlySet<Type> Slotted { get; } = new HashSet<Type> { typeof(IArmorGetter), typeof(IArmorAddonGetter) };

    public IReadOnlySet<Type> Raced => Slotted;

    public IReadOnlySet<Type> Typed { get; } = new HashSet<Type> { typeof(IArmorGetter), typeof(IWeaponGetter) };

    public IReadOnlyDictionary<string, Type> Holds { get; } = new Dictionary<string, Type>(StringComparer.Ordinal)
    {
        ["Npc"] = typeof(IItemGetter),
        ["LeveledItem"] = typeof(IItemGetter),
        ["LeveledNpc"] = typeof(INpcSpawnGetter),
        ["LeveledSpell"] = typeof(ISpellRecordGetter),
        ["Outfit"] = typeof(IOutfitTargetGetter),
        ["Container"] = typeof(IItemGetter),
        ["FormList"] = typeof(ISkyrimMajorRecordGetter),
    };

    public IReadOnlyList<Type> PlacedRoots { get; } = [typeof(IPlacedGetter), typeof(IPlacedSimpleGetter)];

    public IReadOnlyList<RecordKind> PlacedReferenceKinds { get; } =
        [new(typeof(IPlacedObjectGetter), PlacedKinds.ObjectReference, null), new(typeof(IPlacedNpcGetter), PlacedKinds.Npc, null)];

    public IReadOnlyList<BipedSlotGroup> SlotGroups { get; } = BipedSlotGroups.Of(
        head: [30, 31, 41, 42, 43, 44, 55],
        torso: [32, 46, 56, 57],
        arms: [33, 34, 58, 59],
        legs: [37, 38, 53, 54],
        pelvis: [49, 52],
        accessories: [35, 36, 45, 47, 48, 60, 61]);

    public bool Owns(IMajorRecordGetter record) => record is ISkyrimMajorRecordGetter;

    public string? HeaderDescription(IModGetter mod) => ((ISkyrimModGetter)mod).ModHeader.Description;

    public uint? BipedSlotFlags(IMajorRecordGetter record) => record switch
    {
        IArmorGetter armor => (uint)(armor.BodyTemplate?.FirstPersonFlags ?? 0),
        IArmorAddonGetter addon => (uint)(addon.BodyTemplate?.FirstPersonFlags ?? 0),
        _ => null,
    };

    public IMajorRecordGetter WithoutChildren(IMajorRecordGetter record) => SkyrimRecordCopy.WithoutChildren(record);

    public IRecordEffects? Effects(Func<FormKey, IMajorRecordGetter?> resolve) => new SkyrimEffects(resolve);

    public IReadOnlySet<FormKey>? PropertyKeywords(IMajorRecordGetter record) => null;

    public bool AddPropertyKeyword(IMajorRecord record, FormKey keyword) => false;

    public bool RemovePropertyKeyword(IMajorRecord record, FormKey keyword) => false;

    public IReadOnlyDictionary<string, string> ObjectModKinds { get; } = new Dictionary<string, string>();

    public IEnumerable<FormKey>? ObjectModTargetKeywords(IMajorRecordGetter record) => null;

    public Type? ObjectModPropertyIds(string recordType) => null;
}
