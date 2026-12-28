// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Contract;
using PatchStudio.Core.Records.Previs;
using Shouldly;

namespace PatchStudio.Core.Tests.Records.Previs;

public sealed class PrevisRulesTests
{
    private const ushort Built = 0x3000;
    private const ushort Before = 0x2000;
    private const ushort After = 0x3500;
    private const uint Hash = 0xABCD;
    private const string Data = "Data";
    private const string ModFolder = "mods/Mod";
    private const string OtherFolder = "mods/Other";

    private static readonly ModKey Base = ModKey.FromFileName("Base.esm");
    private static readonly ModKey Mod = ModKey.FromFileName("Mod.esp");
    private static readonly ModKey Other = ModKey.FromFileName("Other.esp");
    private static readonly ModKey Game = ModKey.FromFileName("Fallout4.esm");
    private static readonly FormKey Hall = new(Base, 0x800);
    private static readonly FormKey Den = new(Base, 0x801);
    private static readonly FormKey Chair = new(Base, 0x900);
    private static readonly FormKey Rock = new(Base, 0xA00);

    [Fact]
    public void AnOverrideOfACombinedReferenceNewerThanThePrecombinesInThePluginWinningTheCellTurnsThemOff()
    {
        var load = Load([Version(Base), Version(Mod)], [Ref(Base, Before), Ref(Mod, After)]);

        Faults(load).ShouldBe([(PrevisFaultKind.TurnedOffByGame, Mod, (FormKey?)Chair)]);
    }

    [Fact]
    public void AnUndatedOverrideTurnsThemOffAndAnOlderOneDoesNot()
    {
        Faults(Load([Version(Base), Version(Mod)], [Ref(Base, Before), Ref(Mod, 0)])).ShouldBe([(PrevisFaultKind.TurnedOffByGame, Mod, (FormKey?)Chair)]);
        Faults(Load([Version(Base), Version(Mod)], [Ref(Base, Before), Ref(Mod, Before)])).ShouldBeEmpty();
    }

    [Fact]
    public void ANewerOverrideFromAnotherPluginThanTheCellsWinnerLeavesThePrecombinesOutdatedUnlessItIsTheMastersOwn()
    {
        var versions = new[] { Version(Base), Version(Other) };
        var refs = new[] { Ref(Base, Before), Ref(Mod, After) };

        Faults(Load(versions, refs)).ShouldBe([(PrevisFaultKind.Outdated, Mod, (FormKey?)Chair)]);
        Faults(Load(versions, refs) with { SameAsMaster = (_, _) => true }).ShouldBeEmpty();
    }

    [Fact]
    public void AReferenceDeletedOrDisabledAfterIsStillDrawnAndOneMovedToAnotherCellShowsTwice()
    {
        Faults(Load([Version(Base), Version(Mod)], [Ref(Base, Before), Ref(Mod, Before) with { Deleted = true }])).ShouldBe([(PrevisFaultKind.StillDrawn, Mod, (FormKey?)Chair)]);
        Faults(Load([Version(Base), Version(Mod)], [Ref(Base, Before), Ref(Mod, Before) with { Disabled = true }])).ShouldBe([(PrevisFaultKind.StillDrawn, Mod, (FormKey?)Chair)]);
        Faults(Load([Version(Base), Version(Mod)], [Ref(Base, Before), Ref(Mod, Before) with { Home = Den }])).ShouldBe([(PrevisFaultKind.Moved, Mod, (FormKey?)Chair)]);
    }

    [Fact]
    public void ABaseObjectThatIsNoStaticCannotBeCombinedAndAStaticsNewerModelOutdatesThem()
    {
        Faults(Load([Version(Base), Version(Mod)], [Ref(Base, Before), Ref(Mod, Before)]) with { Combinable = new HashSet<FormKey>() })
            .ShouldBe([(PrevisFaultKind.NotCombinable, Mod, (FormKey?)Chair)]);
        var bases = new Dictionary<FormKey, IReadOnlyList<PrevisBaseVersion>> { [Rock] = [new(Base, "Rock.nif", Before), new(Other, "Boulder.nif", After)] };

        Faults(Load([Version(Base)], [Ref(Base, Before)]) with { Bases = bases }).ShouldBe([(PrevisFaultKind.ModelChanged, Other, (FormKey?)Rock)]);
    }

    [Fact]
    public void TurningPrevisOffIsBlamedOnThePluginThatFirstDidIt()
    {
        var load = Load([Version(Base) with { Visi = Built }, Version(Mod) with { NoPreVis = true }, Version(Other) with { NoPreVis = true }], [Ref(Base, Before)]);

        Faults(load).ShouldBe([(PrevisFaultKind.PrevisTurnedOff, Mod, null)]);
    }

    [Fact]
    public void RemovingTheCombinedReferencesOrTheDateTurnsThePrecombinesOff()
    {
        var removed = Load([Version(Base), Version(Mod) with { HasXcri = false, Pcmb = 0, Meshes = [], References = [] }, Version(Other) with { HasXcri = false, Pcmb = 0, Meshes = [], References = [] }], []);
        var undated = Load([Version(Base), Version(Mod) with { Pcmb = 0 }], [Ref(Base, Before)]);

        Faults(removed).ShouldBe([(PrevisFaultKind.PrecombinesRemoved, Mod, null)]);
        Faults(undated).ShouldBe([(PrevisFaultKind.PrecombinesUndated, Mod, null)]);
    }

    [Fact]
    public void ADateWithoutCombinedReferencesOverAVersionWithThemTakesThemFromBelow()
    {
        var load = Load([Version(Base) with { Pcmb = 0 }, Version(Mod) with { HasXcri = false, Meshes = [], References = [] }], []);

        Faults(load).ShouldBe([(PrevisFaultKind.ReferencesFromBelow, Mod, null)]);
    }

    [Fact]
    public void ACellALightPluginAddsWithPrecombinesIsAFault()
    {
        var plugins = new Dictionary<ModKey, PrevisPlugin> { [Base] = new(true, true, [], Data), [Mod] = new(false, false, [Base], ModFolder) };

        Faults(Load([Version(Base)], [Ref(Base, Before)]) with { Plugins = plugins }).ShouldBe([(PrevisFaultKind.LightPlugin, Base, null)]);
    }

    [Fact]
    public void ALandscapeOverrideNewerThanThePrecombinesInTheCellsWinnerTurnsThemOff()
    {
        var land = new FormKey(Base, 0xB00);
        var outside = new PrevisCell(Hall, new FormKey(Base, 0xC00), new P2Int(0, 0),
            [Version(Base) with { Land = new(land, Before) }, Version(Mod) with { Land = new(land, After) }]);

        Faults(Load([], [Ref(Base, Before)]) with { Cells = [outside] }).ShouldBe([(PrevisFaultKind.TurnedOffByGame, Mod, (FormKey?)land)]);
    }

    [Fact]
    public void APluginsOwnReferenceOrLandscapeNewerThanItsCellsPrecombinesTurnsThemOffToo()
    {
        Faults(Load([Version(Base)], [Ref(Base, After)])).ShouldBe([(PrevisFaultKind.TurnedOffByGame, Base, (FormKey?)Chair)]);
        Faults(Load([Version(Base)], [Ref(Base, 0)])).ShouldBe([(PrevisFaultKind.TurnedOffByGame, Base, (FormKey?)Chair)]);

        var land = new FormKey(Base, 0xB00);
        var outside = new PrevisCell(Hall, new FormKey(Base, 0xC00), new P2Int(0, 0), [Version(Base) with { Land = new(land, After) }]);

        Faults(Load([], [Ref(Base, Before)]) with { Cells = [outside] }).ShouldBe([(PrevisFaultKind.TurnedOffByGame, Base, (FormKey?)land)]);
    }

    [Fact]
    public void AMastersNewerReferenceTurnsThemOffUnderALaterCellRecordOnlyInAnInterior()
    {
        var versions = new[] { Version(Base), Version(Mod) };
        var outside = new PrevisCell(Hall, new FormKey(Base, 0xC00), new P2Int(0, 0), versions);

        Faults(Load(versions, [Ref(Base, After)])).ShouldBe([(PrevisFaultKind.TurnedOffByGame, Mod, (FormKey?)Chair)]);
        Faults(Load([], [Ref(Base, After)]) with { Cells = [outside] }).ShouldBe([(PrevisFaultKind.Outdated, Mod, (FormKey?)Chair)]);
    }

    [Fact]
    public void ADeletedReferencePrevisStillShowsAndHidesIsBlamedOnThePluginDeletingItUnlessCombinedOrPrevisIsOff()
    {
        var lamp = new FormKey(Base, 0x902);
        PrevisLoad Shown(PrevisCellVersion version) => Load([version], [Ref(Base, Before)]) with { Deleted = new Dictionary<FormKey, ModKey> { [lamp] = Mod, [Chair] = Other } };
        var version = Version(Base) with { Visi = Built, Previs = [lamp, Chair, new FormKey(Base, 0x903)] };

        Faults(Shown(version)).ShouldBe([(PrevisFaultKind.DeletedInPrevis, Mod, (FormKey?)lamp)]);
        Faults(Shown(version with { References = [], Meshes = [], HasXcri = false, Pcmb = 0, Previs = [lamp] })).ShouldBe([(PrevisFaultKind.DeletedInPrevis, Mod, (FormKey?)lamp)]);
        Faults(Shown(version with { Visi = 0 })).ShouldBeEmpty();
        Faults(Shown(version with { NoPreVis = true })).ShouldNotContain(f => f.Item1 == PrevisFaultKind.DeletedInPrevis);
    }

    [Theory]
    [InlineData((int)PrevisTies.EnableParent)]
    [InlineData((int)PrevisTies.AttachRef)]
    [InlineData((int)PrevisTies.Emittance)]
    [InlineData((int)PrevisTies.LocationRefType)]
    [InlineData((int)PrevisTies.Script)]
    [InlineData((int)PrevisTies.Link)]
    public void AnOverrideTyingACombinedReferenceToSomethingLeavesItNotCombinableUnlessItWasTiedAlready(int ties)
    {
        var tied = Ref(Mod, Before) with { Ties = (PrevisTies)ties };

        Faults(Load([Version(Base)], [Ref(Base, Before), tied])).ShouldBe([(PrevisFaultKind.NotCombinable, Mod, (FormKey?)Chair)]);
        Faults(Load([Version(Base)], [tied with { Plugin = Base }, tied])).ShouldBeEmpty();
        Faults(Load([Version(Base)], [tied with { Plugin = Base }])).ShouldBeEmpty();
        Faults(Load([Version(Base)], [Ref(Base, Before), tied, Ref(Other, Before)])).ShouldBeEmpty();
    }

    [Fact]
    public void AMissingMeshIsBlamedOnThePluginThatFirstNamedIt()
    {
        var load = Load([Version(Base), Version(Mod)], [Ref(Base, Before)]) with { File = _ => null };

        load.ShouldSatisfyAllConditions(() => PrevisRules.Of(load).Select(f => (f.Kind, f.Blamed, f.Mesh)).ShouldBe([(PrevisFaultKind.MeshMissing, Base, $"meshes/precombined/Base.esm/00000800_{Hash:x8}_oc.nif")]));
    }

    [Fact]
    public void MeshesFromSeveralPluginsAreMixedAndAPartialOwnerBreaksThem()
    {
        uint second = 0xEF01;
        var versions = new[] { Version(Base) with { Meshes = [Hash, second] }, Version(Mod) with { Meshes = [Hash, second] }, Version(Other) with { Meshes = [Hash, second] } };
        PrevisMeshFile Owned(string path) => path.Contains($"{second:x8}", StringComparison.Ordinal) ? new(false, [Other], OtherFolder) : new(false, [Mod], ModFolder);

        Faults(Load(versions, [Ref(Base, Before)]) with { File = Owned }).ShouldBe([(PrevisFaultKind.MeshesMixed, Other, null)]);
        Faults(Load([versions[0], versions[1] with { Partial = true }, versions[2]], [Ref(Base, Before)]) with { File = _ => new(false, [Mod], ModFolder) })
            .ShouldBe([(PrevisFaultKind.PartialMeshOwner, Mod, null)]);
    }

    [Fact]
    public void AMeshAnotherModsVersionPairsWithOtherReferencesIsBlamedOnTheFirstPluginPairingItAsTheWinnerDoes()
    {
        Faults(MeshFrom(Data, Version(Base), Version(Mod) with { References = Changed }, Version(Other) with { References = Changed }))
            .ShouldBe([(PrevisFaultKind.ReferencesDiffer, Mod, null)]);
        Faults(MeshFrom(ModFolder, Version(Base), Version(Mod) with { References = Changed }, Version(Other))).ShouldBe([(PrevisFaultKind.ReferencesDiffer, Other, null)]);
    }

    [Fact]
    public void AMeshFromTheWinnersOwnModMatchesItWhicheverPluginNamesTheArchive()
    {
        var load = MeshFrom(ModFolder, Version(Base), Version(Mod), Version(Other) with { References = Changed });

        Faults(load with { Plugins = Installed(ModFolder, ModFolder) }).ShouldBeEmpty();
        Faults(MeshFrom(Data, Version(Base), Version(Mod), Version(Other) with { References = Changed }) with { Plugins = Installed(Data, Data) }).ShouldBeEmpty();
    }

    [Fact]
    public void AMeshPairedAlikeOrThatNoVersionFromItsModListsIsNoFault()
    {
        const uint second = 0xEF01;
        (FormKey, uint)[] elsewhere = [(Chair, Hash), (new FormKey(Base, 0x901), second)];

        Faults(MeshFrom(Data, Version(Base), Version(Mod) with { References = elsewhere })).ShouldBeEmpty();
        Faults(MeshFrom(ModFolder, Version(Base), Version(Mod) with { Meshes = [second], References = [(Chair, second)] }, Version(Other))).ShouldBeEmpty();
    }

    [Fact]
    public void ALooseMeshMadeForAnotherModsVersionIsFoundToo()
    {
        var load = MeshFrom(Data, Version(Base), Version(Mod) with { References = Changed }) with { File = _ => new(true, [], Data) };

        Faults(load).ShouldBe([(PrevisFaultKind.ReferencesDiffer, Mod, null)]);
    }

    [Fact]
    public void AnOverrideTheMeshOwnerDoesNotMasterOutdatesItsPrecombines()
    {
        var load = Load([Version(Base), Version(Mod)], [Ref(Base, Before), Ref(Other, Before)]) with { File = _ => new(false, [Mod], ModFolder) };

        Faults(load).ShouldBe([(PrevisFaultKind.Outdated, Other, (FormKey?)Chair)]);
    }

    [Fact]
    public void FaultsTheGamesOwnPluginsCauseAreLeftOut()
    {
        var load = Load([Version(Base), Version(Game)], [Ref(Base, Before), Ref(Game, After)]) with { Game = new HashSet<ModKey> { Game } };

        Faults(load).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Fallout4.esm", 0xDE24u, 0x0971F8CAu, "meshes/precombined/0000de24_0971f8ca_oc.nif")]
    [InlineData("DLCNukaWorld.esm", 0x003151u, 0x1F475F65u, "meshes/precombined/DLCNukaWorld.esm/00003151_1f475f65_oc.nif")]
    public void AMeshIsWherePrevisibineWritesIt(string plugin, uint cell, uint mesh, string path) =>
        PrevisMeshPath.Of(new FormKey(ModKey.FromFileName(plugin), cell), mesh).ShouldBe(path);

    private static List<(PrevisFaultKind, ModKey, FormKey?)> Faults(PrevisLoad load) => [.. PrevisRules.Of(load).Select(f => (f.Kind, f.Blamed, f.Subject))];

    private static PrevisCellVersion Version(ModKey plugin) => new(plugin, false, false, Built, 0, true, [Hash], [(Chair, Hash)], null, [], null);

    private static PrevisReferenceVersion Ref(ModKey plugin, ushort date) => new(plugin, Hall, date, false, false, false, new P3Float(10, 10, 0), default, 1f, Rock);

    private static (FormKey, uint)[] Changed => [(Chair, Hash), (new FormKey(Base, 0x901), Hash)];

    private static PrevisLoad MeshFrom(string folder, params PrevisCellVersion[] versions) => Load(versions, [Ref(Base, Before)]) with { File = _ => new(false, [Mod], folder) };

    private static Dictionary<ModKey, PrevisPlugin> Installed(string mod, string other) => new()
    {
        [Base] = new(true, false, [], Data),
        [Mod] = new(false, false, [Base], mod),
        [Other] = new(false, false, [Base], other),
    };

    private static PrevisLoad Load(PrevisCellVersion[] versions, PrevisReferenceVersion[] refs) => new(
        versions.Length == 0 ? [] : [new PrevisCell(Hall, null, null, versions)],
        refs.Length == 0 ? new Dictionary<FormKey, IReadOnlyList<PrevisReferenceVersion>>() : new() { [Chair] = refs },
        new HashSet<FormKey> { Rock },
        new Dictionary<FormKey, IReadOnlyList<PrevisBaseVersion>>(),
        Installed(ModFolder, OtherFolder),
        new HashSet<ModKey>(),
        new Dictionary<FormKey, ModKey>(),
        _ => new(false, [Mod], ModFolder),
        (_, _) => false);
}
