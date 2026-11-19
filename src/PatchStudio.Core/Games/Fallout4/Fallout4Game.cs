// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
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

    public Type Armor => typeof(IArmorGetter);

    public IReadOnlySet<Type> Slotted { get; } = new HashSet<Type> { typeof(IArmorGetter), typeof(IArmorAddonGetter) };

    public IReadOnlySet<Type> Raced => Slotted;

    public IReadOnlySet<Type> Typed { get; } = new HashSet<Type> { typeof(IWeaponGetter) };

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

    public bool Owns(IMajorRecordGetter record) => record is IFallout4MajorRecordGetter;

    public uint? BipedSlotFlags(IMajorRecordGetter record) => record switch
    {
        IArmorGetter armor => (uint)(armor.BipedBodyTemplate?.FirstPersonFlags ?? 0),
        IArmorAddonGetter addon => (uint)(addon.BodyTemplate?.FirstPersonFlags ?? 0),
        _ => null,
    };

    public IMajorRecordGetter WithoutChildren(IMajorRecordGetter record) => Fallout4RecordCopy.WithoutChildren(record);
}
