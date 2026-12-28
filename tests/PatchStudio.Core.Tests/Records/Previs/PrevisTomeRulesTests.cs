// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Contract;
using PatchStudio.Core.Records.Previs;
using Shouldly;

namespace PatchStudio.Core.Tests.Records.Previs;

public sealed class PrevisTomeRulesTests
{
    private const ushort Built = 0x3000;
    private const ushort Before = 0x2000;
    private const ushort After = 0x3500;
    private const uint Hash = 0xABCD;
    private const string Data = "Data";
    private const string CityFolder = "mods/City";
    private const string PrevisFolder = "mods/Previs";

    private static readonly ModKey Base = ModKey.FromFileName("Base.esm");
    private static readonly ModKey City = ModKey.FromFileName("City.esp");
    private static readonly ModKey Rebuilt = ModKey.FromFileName("Previs.esp");
    private static readonly FormKey World = new(Base, 0x700);
    private static readonly FormKey Centre = new(Base, 0x800);
    private static readonly FormKey Side = new(Base, 0x801);
    private static readonly FormKey Chair = new(Base, 0x900);
    private static readonly FormKey Lamp = new(Base, 0x901);
    private static readonly FormKey Land = new(Base, 0xB00);

    [Fact]
    public void ACellsTomeIsNamedForItsClustersCentreInTheFolderOfItsOwnPlugin() =>
        PrevisTomePath.Of(new FormKey(ModKey.FromFileName("Fallout4.esm"), 0xDE24), new FormKey(Base, 0x1DE25)).ShouldBe("vis/Fallout4.esm/0001de25.uvd");

    [Fact]
    public void AMissingTomeIsBlamedOnThePluginThatDatedItInEachCellThatNeedsIt()
    {
        var load = Load(null, Cell(Centre, Version(Base) with { Visi = Before }, Version(Rebuilt), Version(City)), Cell(Side, Version(Base) with { References = [], Meshes = [], Pcmb = 0 }));

        PrevisTomeRules.Of(load).ShouldBe([new PrevisFault(Centre, PrevisFaultKind.PrevisMissing, Rebuilt, Mesh: "vis/Base.esm/00000800.uvd")]);
    }

    [Fact]
    public void ACellWithPrevisOffUndatedOrOfALightPluginNeedsNoTome()
    {
        Kinds(Load(null, Cell(Centre, Version(Base) with { NoPreVis = true }))).ShouldBeEmpty();
        Kinds(Load(null, Cell(Centre, Version(Base) with { Visi = 0 }))).ShouldBeEmpty();
        var light = Load(null, Cell(Centre, Version(Base)));
        Kinds(light with { Plugins = new Dictionary<ModKey, PrevisPlugin> { [Base] = new(true, true, [], Data) } }).ShouldBeEmpty();
    }

    [Fact]
    public void OnlyRealReferencesNotThePlaceholderNeedATome()
    {
        var bare = Version(Base) with { References = [], Meshes = [], Pcmb = 0 };

        Kinds(Load(null, Cell(Centre, bare with { Previs = [Lamp] }))).ShouldBe([(Centre, PrevisFaultKind.PrevisMissing, Base)]);
        Kinds(Load(null, Cell(Centre, bare with { Previs = [new FormKey(ModKey.FromFileName("Fallout4.esm"), 0x1C26C2)] }))).ShouldBeEmpty();
    }

    [Fact]
    public void PrecombinesNewerThanTheClustersTomeAreBlamedOnThePluginThatDatedThem()
    {
        var side = Cell(Side, Version(Base), Version(Rebuilt), Version(City) with { Pcmb = After, Visi = After });

        Kinds(Load(PrevisFolder, Cell(Centre, Version(Base), Version(Rebuilt)), side)).ShouldBe([(Side, PrevisFaultKind.PrevisOlder, City)]);
        Kinds(Load(CityFolder, Cell(Centre, Version(Base), Version(Rebuilt)), side)).ShouldBeEmpty();
    }

    [Fact]
    public void ATomeCoversTheCellsNamingItsCentreEvenWhereOnlyAnEarlierPluginNamesIt()
    {
        var side = Cell(Side, Version(Base), Version(City) with { Pcmb = After, Centre = null });

        Kinds(Load(PrevisFolder, Cell(Centre, Version(Base), Version(Rebuilt)), side)).ShouldBe([(Side, PrevisFaultKind.PrevisOlder, City)]);
    }

    [Fact]
    public void ATomeBuiltWithoutThePluginWhosePrecombinesTheCellUsesIsMadeForOthers()
    {
        var load = Load(PrevisFolder, Cell(Centre, Version(Base), Version(City), Version(Rebuilt)));

        Kinds(load).ShouldBe([(Centre, PrevisFaultKind.PrevisForOther, City)]);
        Kinds(load with { Plugins = Plugins(City) }).ShouldBeEmpty();
    }

    [Fact]
    public void LandscapeNewerThanTheTomeIsAFaultUnlessItsMakerKnewThePlugin()
    {
        static PrevisLoad Changed(ushort date)
        {
            var load = Load(PrevisFolder, Cell(Centre, Version(Base) with { Land = new(Land, Before) }, Version(Rebuilt), Version(City) with { Land = new(Land, date) }));
            return load with { File = path => new(false, [], path.StartsWith("vis", StringComparison.Ordinal) ? PrevisFolder : Data) };
        }

        PrevisTomeRules.Of(Changed(After)).ShouldBe([new PrevisFault(Centre, PrevisFaultKind.LandAfterPrevis, City, Land)]);
        Kinds(Changed(0)).ShouldBe([(Centre, PrevisFaultKind.LandAfterPrevis, City)]);
        Kinds(Changed(Before)).ShouldBeEmpty();
        Kinds(Changed(After) with { Plugins = Plugins(City) }).ShouldBeEmpty();
    }

    [Fact]
    public void AnEmptyListOverAnEarlierBuildsLeavesItsReferencesInForceWhileTheyAreStillPlacedAndNotCombined()
    {
        static List<FormKey?> Left(PrevisCellVersion winner, string tome = PrevisFolder, params PrevisReferenceVersion[] lamp)
        {
            var load = Load(tome, Cell(Centre, Version(Base) with { Visi = Before, Previs = [Lamp] }, winner));
            return [.. PrevisTomeRules.Of(load with { References = new Dictionary<FormKey, IReadOnlyList<PrevisReferenceVersion>> { [Lamp] = lamp.Length == 0 ? [Placed] : lamp } })
                .Where(f => f.Kind == PrevisFaultKind.PrevisFromBelow).Select(f => f.Subject)];
        }

        Left(Version(Rebuilt)).ShouldBe([Lamp]);
        Left(Version(Rebuilt), PrevisFolder, Placed, Placed with { Deleted = true }).ShouldBeEmpty();
        Left(Version(Rebuilt), PrevisFolder, Placed, Placed with { Disabled = true }).ShouldBeEmpty();
        Left(Version(Rebuilt) with { References = [(Lamp, Hash)] }).ShouldBeEmpty();
        Left(Version(Rebuilt) with { Previs = [new FormKey(ModKey.FromFileName("Fallout4.esm"), 0x1C26C2)] }).ShouldBeEmpty();
        Left(Version(City) with { Visi = Before }, Data).ShouldBeEmpty();
        Left(Version(Rebuilt), PrevisFolder, Placed with { Home = Side }).ShouldBeEmpty();
        Left(Version(Rebuilt), PrevisFolder, Placed with { Base = new FormKey(Base, 0x17) }).ShouldBeEmpty();
    }

    [Fact]
    public void AReferenceLeftInForceIsOnlyFoundWhereTheListingPluginsMastersAreInTheGamesOrder()
    {
        var sign = new FormKey(City, 0x902);
        var cell = Cell(Centre, Version(Base), Version(City) with { Visi = Before, Previs = [sign] }, Version(Rebuilt));
        var load = Load(PrevisFolder, cell) with { References = new Dictionary<FormKey, IReadOnlyList<PrevisReferenceVersion>> { [sign] = [Placed with { Plugin = City }] } };
        var moved = new Dictionary<ModKey, PrevisPlugin>(load.Plugins) { [City] = load.Plugins[City] with { Index = 5 } };

        Kinds(load).ShouldContain((Centre, PrevisFaultKind.PrevisFromBelow, Rebuilt));
        Kinds(load with { Plugins = moved }).ShouldNotContain(f => f.Item2 == PrevisFaultKind.PrevisFromBelow);
    }

    [Fact]
    public void APluginBringingBackEarlierPrecombinesOverTheTomesMakerIsBlamedForThem()
    {
        var cell = Cell(Centre, Version(Base) with { Pcmb = After }, Version(Rebuilt), Version(City) with { Pcmb = After });

        Kinds(Load(PrevisFolder, cell)).ShouldBe([(Centre, PrevisFaultKind.PrevisOlder, City)]);
    }

    [Fact]
    public void ATomeOfAModThatOverridesNoneOfTheClusterIsNotJudged() =>
        Kinds(Load("mods/Unknown", Cell(Centre, Version(Base), Version(City) with { Pcmb = After }))).ShouldBeEmpty();

    private static List<(FormKey, PrevisFaultKind, ModKey)> Kinds(PrevisLoad load) => [.. PrevisTomeRules.Of(load).Select(f => (f.Cell, f.Kind, f.Blamed))];

    private static PrevisReferenceVersion Placed => new(Base, Centre, Before, false, false, false, default, default, 1f, Chair);

    private static PrevisCell Cell(FormKey cell, params PrevisCellVersion[] versions) => new(cell, World, new P2Int(0, 0), versions);

    private static PrevisCellVersion Version(ModKey plugin) => new(plugin, false, false, Built, Built, true, [Hash], [(Chair, Hash)], null, [], Centre);

    private static Dictionary<ModKey, PrevisPlugin> Plugins(params ModKey[] known) => new()
    {
        [Base] = new(true, false, [], Data, 0),
        [City] = new(false, false, [Base], CityFolder, 1),
        [Rebuilt] = new(false, false, [Base, .. known], PrevisFolder, 2),
    };

    // the tome from a mod, or none; the meshes from the city's
    private static PrevisLoad Load(string? tome, params PrevisCell[] cells) => new(
        cells, new Dictionary<FormKey, IReadOnlyList<PrevisReferenceVersion>>(), new HashSet<FormKey>(), new Dictionary<FormKey, IReadOnlyList<PrevisBaseVersion>>(),
        Plugins(), new HashSet<ModKey>(), new Dictionary<FormKey, ModKey>(),
        path => !path.StartsWith("vis", StringComparison.Ordinal) ? new(false, [], CityFolder) : tome is null ? null : new(false, [], tome), (_, _) => false);
}
