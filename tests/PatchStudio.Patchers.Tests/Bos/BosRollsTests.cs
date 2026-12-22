// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using Shouldly;
using F4 = Mutagen.Bethesda.Fallout4;
using Sse = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Bos;

/// <summary>Seeded rolls against what the same lines give in a C++ program built from BOS's generator header, boost's hash and MSVC's
/// distributions.</summary>
public sealed class BosRollsTests
{
    private const string Swap = "Chair|TargetC,TargetA,TargetE,TargetB,TargetD|NONE|chance(50,7)";
    private const string Move = "Bench|pos(-10/10,-20/20,5),rot(0/90,0,-400/-380),scale(50/150)";
    private const string Several = "KeyC,KeyA,KeyB|TargetC,TargetA,TargetE,TargetB,TargetD|NONE|chance(100,11)";

    private static readonly string[] Bases = ["Chair", "Bench", "KeyA", "KeyB", "KeyC", "TargetA", "TargetB", "TargetC", "TargetD", "TargetE"];

    // each of 16 references in the master, then in a full plugin, then in a light one: the target's letter, or - for a failed chance
    [Theory]
    [InlineData(GameRelease.Fallout4, "1.1.0.0", "ADED-ED--E-C--BCDC-B---DED--AEDBC---C-C-B----DA-")]
    [InlineData(GameRelease.Fallout4, "2.2.0.0", "ACA--AA--C-A--AACC-A---EEA--ACCCE---E-E-C----CC-")]
    [InlineData(GameRelease.SkyrimSE, "3.4.1.0", "--CCC-C-A-E-ECCC-A--C-AACEA----A---AAAE-A-ECC-E-")]
    [InlineData(GameRelease.SkyrimSE, "3.5.0.0", "--AAA-A-B-C-CAAA-B--A-BBACB----B---BBBC-B-CAA-C-")]
    [InlineData(GameRelease.SkyrimSE, "4.0.0.0", "--E-A--EB-D-E-CC-----------A-A-D-BAD-D-EC----EE-")]
    public void AChanceAndAPickFromSeveralTargetsComeOutAsInGame(GameRelease game, string version, string picks)
    {
        var list = new Modlist(game, version, "Chair", $"[Forms]\n{Swap}\n");

        string.Concat(list.References.Select(r => list.Changes(r) is [SetLink { Value: { } target }] ? list.Name(target)[^1..] : "-")).ShouldBe(picks);
        list.Layer.Problems.ShouldBeEmpty();
    }

    // position X and Y, rotation X and Z, and scale of the first reference in each plugin
    [Theory]
    [InlineData(GameRelease.Fallout4, "1.1.0.0",
        "-5.15753508 -10.3150702 0.380326331 -6.28318548 74.212326|-9.60525417 -19.2105083 0.0310032852 -6.28318548 51.973732|-0.0588951111 -0.117790222 0.780772567 -6.28318548 99.7055206")]
    [InlineData(GameRelease.Fallout4, "2.2.0.0",
        "-5.15753508 -10.3150702 0.380326331 -6.28318548 74.212326|-9.60525417 -19.2105083 0.0310032852 -6.28318548 51.973732|-0.0588951111 -0.117790222 0.780772567 -6.28318548 99.7055206")]
    [InlineData(GameRelease.SkyrimSE, "3.5.0.0",
        "9.10804749 18.216095 1.50074255 -6.28318548 145.540237|0.267288208 0.534576416 0.806391001 -6.28318548 101.336441|1.57874107 3.15748215 0.909392238 -6.28318548 107.893707")]
    [InlineData(GameRelease.SkyrimSE, "4.0.0.0",
        "6.16040039 2.424963 0.396304011 -6.28318548 106.976318|9.6913166 -4.36933708 0.33718282 -6.28318548 69.1302338|-7.92681599 -5.90248108 0.740766227 -6.28318548 50.4206581")]
    public void ValuesFromRangesComeOutAsInGame(GameRelease game, string version, string moves)
    {
        var list = new Modlist(game, version, "Bench", $"[Transforms]\n{Move}\n");

        foreach (var (reference, move) in new[] { list.References[0], list.References[16], list.References[32] }.Zip(moves.Split('|')))
        {
            var values = move.Split(' ').Select(v => (double)float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            list.Changes(reference).ShouldBe(
            [
                new SetField(RecordField.PositionX, values[0]),
                new SetField(RecordField.PositionY, values[1]),
                new SetField(RecordField.PositionZ, 5),
                new SetField(RecordField.RotationX, values[2]),
                new SetField(RecordField.RotationY, 0),
                new SetField(RecordField.RotationZ, values[3]),
                new SetField(RecordField.Scale, values[4]),
            ], ignoreOrder: true);
        }
        list.Layer.Problems.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("3.4.1.0", "BAC")]
    [InlineData("3.5.0.0", "BAC")]
    [InlineData("4.0.0.0", "ADB")]
    public void EachOfSeveralKeysIsGivenItsOwnTargetAsWhenTheGameLoads(string version, string targets)
    {
        string.Concat(Bases.Where(b => b.StartsWith("Key", StringComparison.Ordinal)).Select(key =>
        {
            var list = new Modlist(GameRelease.SkyrimSE, version, key, $"[Forms]\n{Several}\n");
            return list.Name(list.Changes(list.References[0]).ShouldHaveSingleItem().ShouldBeOfType<SetLink>().Value!.Value)[^1..];
        })).ShouldBe(targets);
    }

    [Theory]
    [InlineData(GameRelease.SkyrimSE, null)]
    [InlineData(GameRelease.SkyrimSE, "3.4.0.0")]
    [InlineData(GameRelease.SkyrimSE, "5.0.0.0")]
    [InlineData(GameRelease.Fallout4, null)]
    [InlineData(GameRelease.Fallout4, "3.0.0.0")]
    public void AReleaseWhoseRollsAreNotKnownLeavesThemPossible(GameRelease game, string? version)
    {
        var list = new Modlist(game, version, "Chair", $"[Forms]\n{Swap}\n");

        list.References.ShouldAllBe(r => list.Changes(r).Count == 0);
        list.References.ShouldAllBe(r => list.Layer.Matches(list.Context(r)).Single().Roll!.OneOf.Count == 5);
        list.Layer.Problems.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(GameRelease.SkyrimSE, "3.5.0.0", "chanceR(50)")]
    [InlineData(GameRelease.SkyrimSE, "4.0.0.0", "chanceR(50)")]
    [InlineData(GameRelease.SkyrimSE, "3.5.0.0", "chanceL(50)")]
    [InlineData(GameRelease.Fallout4, "1.1.0.0", "chanceR(50)")]
    [InlineData(GameRelease.Fallout4, "2.2.0.0", "chanceR(50)")]
    public void AChanceRolledAnewOrByLocationIsPossibleAtTheChanceItsLineGives(GameRelease game, string version, string chance)
    {
        var list = new Modlist(game, version, "Chair", $"[Forms]\nChair|TargetA|NONE|{chance}\n");

        list.References.ShouldAllBe(r => list.Layer.Matches(list.Context(r)).All(m => !m.Decided && m.Roll!.Percent == 50));
        list.Layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void EveryLineTheGameMayGetToIsPossibleInTheOrderTriedUpToOneThatAlwaysApplies()
    {
        var list = new Modlist(GameRelease.SkyrimSE, "3.5.0.0", "Chair", """
            [Forms]
            Chair|TargetE
            Chair|TargetD
            Chair|TargetC,TargetB|NONE|chanceR(40)
            Chair|TargetA|scaleA(150/200)|chanceR(50)
            [Transforms]
            Chair|scaleA(200)
            """);
        var reference = list.Context(list.References[0]);
        SetLink To(string name) => new(RecordLink.BaseObject, list.Form(name));

        list.Layer.Expand(reference).ShouldBeEmpty();
        list.Layer.Matches(reference).ShouldBe(
        [
            new RuleMatch(Line(2), [new(To("TargetE"), Line(3))]),
            new RuleMatch(Line(5), [new(To("TargetA")), new(new FrameworkAction("bos", "properties", "scaleA(150/200)"))], Decided: false, new RuleRoll(50, [])),
            new RuleMatch(Line(4), [], Decided: false, new RuleRoll(40, [To("TargetB"), To("TargetC")])),
            new RuleMatch(Line(3), [new(To("TargetD"))], Decided: false, new RuleRoll(100, [])),
            new RuleMatch(Line(7), [new(new SetField(RecordField.Scale, 2))], Decided: false, new RuleRoll(100, [])),
        ], RuleMatchComparer.Instance);
        list.Layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void ATransformThatAppliesWhateverASwapRollsIsCertain()
    {
        var list = new Modlist(GameRelease.SkyrimSE, "3.5.0.0", "Chair", "[Forms]\nChair|TargetA|NONE|chanceR(50)\n[Transforms]\nChair|scaleA(200)\n");

        list.References.ShouldAllBe(r => list.Changes(r).SequenceEqual(new Change[] { new SetField(RecordField.Scale, 2) }));
    }

    [Fact]
    public void ATransformGivesWayWhenEverySwapThatMayApplyHasPropertiesOfItsOwn()
    {
        var list = new Modlist(GameRelease.SkyrimSE, "3.5.0.0", "Chair", "[Forms]\nChair|TargetB|scaleA(50)\nChair|TargetA|scaleA(150)|chanceR(50)\n[Transforms]\nChair|scaleA(200)\n");

        list.Layer.Matches(list.Context(list.References[0])).Select(m => m.Source.Line).ShouldBe([3, 2]);
    }

    [Fact]
    public void ACertainSwapWithAValueDrawnAnewIsAppliedWithTheValueOnlyPossible()
    {
        var list = new Modlist(GameRelease.SkyrimSE, "3.5.0.0", "Chair", "[Forms]\nChair|TargetA|rotR(0,0,0/360)|chanceR(100)\n");
        var swap = new SetLink(RecordLink.BaseObject, list.Form("TargetA"));

        list.Changes(list.References[0]).ShouldBe([swap]);
        list.Layer.Matches(list.Context(list.References[0])).ShouldBe(
        [
            new RuleMatch(Line(2), [new(new FrameworkAction("bos", "properties", "rotR(0,0,0/360)"))], Decided: false, new RuleRoll(100, [])),
            new RuleMatch(Line(2), [new(swap)]),
        ], RuleMatchComparer.Instance);
    }

    private static RuleSource Line(int line) => new("A_SWAP.ini", line);

    // the game names a reference of the first plugin by Skyrim.esm whoever changes it, but which plugin any other counts under is not known
    [Theory]
    [InlineData(GameRelease.SkyrimSE, "3.5.0.0", 0, true)]
    [InlineData(GameRelease.SkyrimSE, "3.5.0.0", 16, false)]
    [InlineData(GameRelease.SkyrimSE, "4.0.0.0", 16, false)]
    [InlineData(GameRelease.Fallout4, "1.1.0.0", 16, true)]
    public void AReferenceAnotherPluginChangesIsDecidedOnlyWhereItsSeedIsTheSameUnderEither(GameRelease game, string version, int reference, bool decided)
    {
        var list = new Modlist(game, version, "Chair", "[Forms]\nChair|TargetA,TargetB\n");
        var context = list.Context(list.References[reference], ModKey.FromFileName("Tiny.esl"));

        list.Layer.Matches(context).ShouldHaveSingleItem().Decided.ShouldBe(decided);
    }

    private sealed class Modlist
    {
        private readonly TestModlist _modlist;
        private readonly IMod[] _plugins;

        public Modlist(GameRelease game, string? version, string placed, string config)
        {
            _plugins = game == GameRelease.Fallout4 ? Fallout4(placed) : Skyrim(placed);
            _modlist = new TestModlist(game, _plugins);
            _modlist.Plugins = _modlist.AllLoaded;
            _modlist.Binary[Po3Tweaks.Path] = [];
            _modlist.Files[version is "4.0.0.0" or "5.0.0.0" ? "BaseObjectSwapper/A_SWAP.ini" : "A_SWAP.ini"] = config;
            if (version is not null)
            {
                _modlist.Versions[game == GameRelease.Fallout4 ? "F4SE/Plugins/po3_BaseObjectSwapperF4.dll" : "SKSE/Plugins/po3_BaseObjectSwapper.dll"] = Version.Parse(version);
            }
            Layer = BuiltPatchers.Open("bos", _modlist).RuntimeLayers.ShouldHaveSingleItem();
        }

        public IRuntimeLayer Layer { get; }

        public FormKey Form(string name) => _plugins[0].EnumerateMajorRecords().First(r => r.EditorID == name).FormKey;

        public string Name(FormKey form) => _plugins[0].EnumerateMajorRecords().First(r => r.FormKey == form).EditorID!;

        public IRecordContext Context(IMajorRecordGetter reference, ModKey? winner = null) => _modlist.Context(reference, winner ?? reference.FormKey.ModKey);

        public IReadOnlyList<Change> Changes(IMajorRecordGetter reference) => [.. Layer.ExpandDeclared(Context(reference)).Select(e => e.Change)];

        public IReadOnlyList<IMajorRecordGetter> References => [.. _plugins.SelectMany(p => p.EnumerateMajorRecords()).Where(r => r.GetType().Name == "PlacedObject")];

        // the bases are 0x100 up in the master, and one is placed 16 times in each plugin from its first ID on
        private static IMod[] Skyrim(string placed)
        {
            var plugins = Plugins("Skyrim.esm").Select(k => new Sse.SkyrimMod(k, Sse.SkyrimRelease.SkyrimSE)).ToArray();
            foreach (var (name, i) in Bases.Select((n, i) => (n, i)))
            {
                plugins[0].Furniture.Add(new Sse.Furniture(new FormKey(plugins[0].ModKey, 0x100 + (uint)i), Sse.SkyrimRelease.SkyrimSE) { EditorID = name });
            }
            foreach (var (plugin, first) in plugins.Zip(First))
            {
                var cell = new Sse.Cell(new FormKey(plugin.ModKey, 0xFF0), Sse.SkyrimRelease.SkyrimSE) { Flags = Sse.Cell.Flag.IsInteriorCell };
                var target = plugins[0].Furniture.First(f => f.EditorID == placed).FormKey;
                for (uint i = 0; i < 16; i++)
                {
                    cell.Temporary.Add(new Sse.PlacedObject(new FormKey(plugin.ModKey, first + i), Sse.SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<Sse.IPlaceableObjectGetter>(target) });
                }
                plugin.Cells.Records.Add(new Sse.CellBlock
                {
                    GroupType = Sse.GroupTypeEnum.InteriorCellBlock,
                    SubBlocks = [new Sse.CellSubBlock { GroupType = Sse.GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
                });
            }
            return plugins;
        }

        private static IMod[] Fallout4(string placed)
        {
            var plugins = Plugins("Fallout4.esm").Select(k => new F4.Fallout4Mod(k, F4.Fallout4Release.Fallout4)).ToArray();
            foreach (var (name, i) in Bases.Select((n, i) => (n, i)))
            {
                plugins[0].Furniture.Add(new F4.Furniture(new FormKey(plugins[0].ModKey, 0x100 + (uint)i), F4.Fallout4Release.Fallout4) { EditorID = name });
            }
            foreach (var (plugin, first) in plugins.Zip(First))
            {
                var cell = new F4.Cell(new FormKey(plugin.ModKey, 0xFF0), F4.Fallout4Release.Fallout4) { Flags = F4.Cell.Flag.IsInteriorCell };
                var target = plugins[0].Furniture.First(f => f.EditorID == placed).FormKey;
                for (uint i = 0; i < 16; i++)
                {
                    cell.Temporary.Add(new F4.PlacedObject(new FormKey(plugin.ModKey, first + i), F4.Fallout4Release.Fallout4) { Base = new FormLinkNullable<F4.IPlaceableObjectGetter>(target) });
                }
                plugin.Cells.Records.Add(new F4.CellBlock
                {
                    GroupType = F4.GroupTypeEnum.InteriorCellBlock,
                    SubBlocks = [new F4.CellSubBlock { GroupType = F4.GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
                });
            }
            return plugins;
        }

        private static readonly uint[] First = [0x1000, 0x800, 0x900];

        private static IEnumerable<ModKey> Plugins(string master) => new[] { master, "Some Mod.esp", "Tiny.esl" }.Select(p => ModKey.FromFileName(p));
    }
}
