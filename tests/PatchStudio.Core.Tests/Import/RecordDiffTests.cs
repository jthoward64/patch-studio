// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using Shouldly;

namespace PatchStudio.Core.Tests.Import;

public sealed class RecordDiffTests
{
    private static readonly SkyrimMod Mod = new(ModKey.FromFileName("Diff.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AChangedOrEmptiedLinkImportsAsSetLinkAndIsNotAlsoCarried()
    {
        var region = new FormKey(Mod.ModKey, 0x900);
        var (before, after) = Versions(new Cell(new FormKey(Mod.ModKey, 0x930), SkyrimRelease.SkyrimSE));
        before.Location.SetTo(new FormKey(Mod.ModKey, 0x901));
        after.Location.SetTo(new FormKey(Mod.ModKey, 0x902));
        before.LightingTemplate.SetTo(region);
        after.LightingTemplate.Clear();

        var edits = Diff(before, after, out var carried);

        edits.ShouldBe(
            [new Edit(after.FormKey, new SetLink(RecordLink.Location, new FormKey(Mod.ModKey, 0x902))), new Edit(after.FormKey, new SetLink(RecordLink.LightingTemplate, null))],
            ignoreOrder: true);
        carried.ShouldBeEmpty();
    }

    [Fact]
    public void AChangedFlagImportsAsSetRecordFlag()
    {
        var (before, after) = Versions(new Cell(new FormKey(Mod.ModKey, 0x931), SkyrimRelease.SkyrimSE));
        after.Flags |= Cell.Flag.PublicArea;
        var (placedBefore, placedAfter) = Versions(new PlacedObject(new FormKey(Mod.ModKey, 0x910), SkyrimRelease.SkyrimSE));
        placedAfter.MajorRecordFlagsRaw |= 0x800;

        Diff(before, after, out var carried).ShouldBe([new Edit(after.FormKey, new SetRecordFlag(RecordFlagKind.PublicArea, true))]);
        carried.ShouldBeEmpty();
        Diff(placedBefore, placedAfter, out _).ShouldBe([new Edit(placedAfter.FormKey, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true))]);
    }

    [Fact]
    public void AWeaponsDataIsCarriedOnlyWhenWhatChangedInItIsMoreThanItsFields()
    {
        var (before, after) = Versions(Mod.Weapons.AddNew("Sword"));
        before.Data = new WeaponData { Speed = 1, Reach = 1 };
        before.Critical = new CriticalData { Damage = 5 };
        after.Data = new WeaponData { Speed = 1.25f, Reach = 1 };
        after.Critical = new CriticalData { Damage = 9 };

        Diff(before, after, out var carried).ShouldBe(
            [new Edit(after.FormKey, new SetField(RecordField.Speed, 1.25)), new Edit(after.FormKey, new SetField(RecordField.CritDamage, 9))], ignoreOrder: true);
        carried.ShouldBeEmpty();

        after.Data.AnimationType = WeaponAnimationType.TwoHandAxe;
        Diff(before, after, out carried).ShouldContain(new Edit(after.FormKey, new SetField(RecordField.Speed, 1.25)));
        carried.ShouldBe([new CarriedChange(CarriedKind.Field, "Data")]);
    }

    [Fact]
    public void AnNpcGivenAFixedLevelInPlaceOfOneFollowingThePlayersCarriesNothingElse()
    {
        var (before, after) = Versions(Mod.Npcs.AddNew("Bandit"));
        before.Configuration.Level = new PcLevelMult { LevelMult = 1 };
        after.Configuration.Level = new NpcLevel { Level = 20 };

        Diff(before, after, out var carried).ShouldBe([new Edit(after.FormKey, new SetField(RecordField.Level, 20))]);
        carried.ShouldBeEmpty();
    }

    [Fact]
    public void ALinkAPluginCannotWriteStaysCarried()
    {
        var (before, after) = Versions(Mod.Worldspaces.AddNew("Tamriel"));
        before.Parent = new WorldspaceParent { Worldspace = new FormLink<IWorldspaceGetter>(new FormKey(Mod.ModKey, 0x920)) };
        after.Parent = new WorldspaceParent { Worldspace = new FormLink<IWorldspaceGetter>(new FormKey(Mod.ModKey, 0x921)) };

        Diff(before, after, out var carried).ShouldBeEmpty();
        carried.ShouldBe([new CarriedChange(CarriedKind.Field, "Parent")]);
    }

    private static (T Before, T After) Versions<T>(T record)
        where T : class, IMajorRecord => (record, (T)(object)record.DeepCopy());

    private static IReadOnlyList<Edit> Diff(IMajorRecordGetter before, IMajorRecordGetter after, out IReadOnlyList<CarriedChange> carried) =>
        RecordDiff.Of(before, after, RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE), out carried);
}
