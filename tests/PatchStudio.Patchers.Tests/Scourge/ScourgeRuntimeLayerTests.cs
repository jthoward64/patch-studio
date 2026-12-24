// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Scourge;

public sealed class ScourgeRuntimeLayerTests
{
    private readonly Fallout4Mod _scourge = new(ModKey.FromFileName("SCOURGE.esp"), Fallout4Release.Fallout4);
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Wasteland.esp"), Fallout4Release.Fallout4);
    private readonly Race _human;
    private readonly Race _ghoul;
    private readonly Faction _raiders;

    public ScourgeRuntimeLayerTests()
    {
        foreach (var id in Enumerable.Range(0x100, 13))
        {
            _scourge.Keywords.AddNew(new FormKey(_scourge.ModKey, (uint)id)).EditorID = $"SCOURGE_Exclude_{id:X}";
        }
        _human = _mod.Races.AddNew("HumanRace");
        _ghoul = _mod.Races.AddNew("GhoulRace");
        _raiders = _mod.Factions.AddNew("RaiderFaction");
    }

    [Fact]
    public void EachMatchingFilterLaysItsGlobalsOverTheEarlierOnesOneAtATimeAndTheLastSetsEveryMultiplier()
    {
        Globals("Human", "Health", enable: 1, min: 50, max: 80, bias: 0.4);
        Globals("Human", "Scale", enable: 1, min: 0.9, max: 1.1);
        Globals("Raider", "Health", max: 120, bias: 0.7);
        var raider = Npc("Raider", _human, faction: _raiders);
        var settler = Npc("Settler", _human);
        var modlist = Modlist();
        modlist.Files["SCOURGE/01_Base.yaml"] = """
            Humans:
              GlobalVariables:
                String: Human
              Races:
                - EditorID: HumanRace
                  FormID: 1
                  Plugin: Wasteland.esp
              ActorValues:
                Health:
                  Mult: 2
            """;
        modlist.Files["SCOURGE/Raiders.yaml"] = """
            Raiders:
              GlobalVariables:
                String: Raider
              Factions:
                - EditorID: RaiderFaction
                  FormID: FFF
                  Plugin: Wasteland.esp
              ActorValues:
                Health:
                  Mult: 1.5
            """;

        Ranges(modlist, raider).ShouldBe(
            new Dictionary<NpcStat, (StatRange, string)>
            {
                [NpcStat.Health] = (new StatRange(50, 120, 0.7, 1.5), "SCOURGE/Raiders.yaml:1"),
                [NpcStat.Scale] = (new StatRange(0.9, 1.1), "SCOURGE/01_Base.yaml:1"),
            },
            ignoreOrder: true);
        Ranges(modlist, settler)[NpcStat.Health].ShouldBe((new StatRange(50, 80, 0.4, 2), "SCOURGE/01_Base.yaml:1"));
        Layer(modlist).Problems.ShouldBeEmpty();
    }

    [Fact]
    public void FiltersOfOneNameAllCountAndOfAKeyRepeatedInOneTheFirst()
    {
        Globals("Human", "Health", enable: 1, min: 50, max: 80);
        Globals("Human", "Scale", enable: 1, min: 0.9, max: 1.1);
        Globals("Late", "Health", max: 120);
        var settler = Npc("Settler", _human);
        var modlist = Modlist();
        modlist.Files["SCOURGE/Twice.yaml"] = """
            Humans:
              GlobalVariables:
                String: Human
              GlobalVariables:
                String: Late
              Races:
                - EditorID: HumanRace
            Humans:
              GlobalVariables:
                String: Late
              Races:
                - EditorID: HumanRace
            """;

        var ranges = Ranges(modlist, settler);
        ranges[NpcStat.Health].ShouldBe((new StatRange(50, 120), "SCOURGE/Twice.yaml:8"));
        ranges[NpcStat.Scale].ShouldBe((new StatRange(0.9, 1.1), "SCOURGE/Twice.yaml:1"));
        Layer(modlist).Problems.ShouldBeEmpty();
    }

    [Fact]
    public void AnNpcListedByFormIdMatchesWhateverElseTheFilterAsksAndOneNamedOnlyByEditorIdIsNotFound()
    {
        Globals("Boss", "Health", enable: 1, min: 500, max: 600);
        var boss = Npc("Boss", _ghoul);
        var named = Npc("Named", _human);
        var modlist = Modlist();
        modlist.Files["SCOURGE/Bosses.yaml"] = $"""
            Bosses:
              GlobalVariables:
                String: Boss
              Forms:
                - EditorID: Boss
                  FormID: 0x{boss.FormKey.ID:X}
                  Plugin: wasteland.ESP
                - EditorID: Named
                  FormID: 0xABCDE
                  Plugin: Wasteland.esp
              Races:
                - EditorID: HumanRace
                  FormID: FFFFFF
                  Plugin: Missing.esp
            """;

        Ranges(modlist, boss)[NpcStat.Health].Range.ShouldBe(new StatRange(500, 600));
        Ranges(modlist, named)[NpcStat.Health].Range.ShouldBe(new StatRange(500, 600));
        Ranges(modlist, Npc("Other", _ghoul)).ShouldBeEmpty();
        Layer(modlist).Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("SCOURGE/Bosses.yaml:8");
    }

    [Fact]
    public void ExclusionKeywordsAndTheEnableGlobalsKeepAStatFromBeingRolled()
    {
        Globals("All", "Health", enable: 1, min: 1, max: 2);
        Globals("All", "FireResist", enable: 1, min: 3, max: 4);
        Globals("All", "Scale", enable: 2, min: 1, max: 1);
        Globals("All", "RadResist", enable: 0, min: 5, max: 6);
        Globals("All", "SpeedMult", enable: 1, min: 7);
        var keyword = _mod.Keywords.AddNew("ActorTypeNPC");
        var shielded = Npc("Shielded", _human, keywords: [keyword.FormKey, new FormKey(_scourge.ModKey, 0x101 + (uint)NpcStat.FireResist)]);
        var untouchable = Npc("Untouchable", _human, keywords: [keyword.FormKey, new FormKey(_scourge.ModKey, 0x100)]);
        var modlist = Modlist();
        modlist.Files["SCOURGE/All.yaml"] = """
            Everyone:
              GlobalVariables:
                String: All
              Keywords:
                - EditorID: ActorTypeNPC
                  FormID: 0
                  Plugin: Wasteland.esp
            """;

        var ranges = Ranges(modlist, shielded).ToDictionary(r => r.Key, r => r.Value.Range);

        ranges.ShouldBe(
            new Dictionary<NpcStat, StatRange>
            {
                [NpcStat.Health] = new(1, 2),
                [NpcStat.FireResist] = new(3, 4, Enabled: false),
                [NpcStat.Scale] = new(1, 1, Enabled: false),
                [NpcStat.RadResist] = new(5, 6, Enabled: false),
            },
            ignoreOrder: true);
        Ranges(modlist, untouchable).ShouldBeEmpty();
    }

    [Fact]
    public void AGenderLeftOutIsUndecidedAndOneSetFalseKeepsThoseNpcsOut()
    {
        Globals("Women", "Health", enable: 1, min: 1, max: 2);
        var woman = Npc("Woman", _human, female: true);
        var man = Npc("Man", _human);
        var modlist = Modlist();
        modlist.Files["SCOURGE/Women.yaml"] = """
            Women:
              GlobalVariables:
                String: Women
              Races:
                - EditorID: HumanRace
              Gender:
                Male: f
            Nobody:
              GlobalVariables:
                String: Women
              Races:
                - EditorID: HumanRace
              Gender:
                Male: no
                Female: FALSE
            """;
        var layer = Layer(modlist);

        Ranges(modlist, woman).ShouldBeEmpty();
        layer.Matches(modlist.Context(woman)).ShouldHaveSingleItem().Decided.ShouldBeFalse();
        Ranges(modlist, man).ShouldBeEmpty();
        layer.Matches(modlist.Context(man)).ShouldBeEmpty();
        layer.Problems.Count.ShouldBe(2);
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("SCOURGE/Women.yaml:1", StringComparison.Ordinal));
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("SCOURGE/Women.yaml:14", StringComparison.Ordinal));
    }

    [Fact]
    public void FilesItCannotReadFiltersItDropsAndStatsAndGlobalsItLacksAreProblems()
    {
        var modlist = Modlist();
        modlist.Files["SCOURGE/Broken.yaml"] = "Bad: [unclosed";
        modlist.Files["SCOURGE/Empty.yaml"] = "";
        modlist.Files["SCOURGE/Notes.yml"] = "Ignored: {}";
        modlist.Files["SCOURGE/Nested/Deep.yaml"] = "Ignored: {}";
        modlist.Files["SCOURGE/Odd.YAML"] = """
            NoConditions:
              GlobalVariables:
                String: Human
            NoGlobals:
              GlobalVariables:
                String: Nothing
              Races:
                - EditorID: HumanRace
              ActorValues:
                Charisma:
                  Mult: 2
            """;

        var problems = Layer(modlist).Problems.Select(p => p.Text).ToList();

        problems.Count.ShouldBe(4);
        problems.ShouldContain(p => p.Contains("SCOURGE/Broken.yaml", StringComparison.Ordinal) && p.Contains("SCOURGE/Empty.yaml", StringComparison.Ordinal));
        problems.ShouldContain(p => p.Contains("SCOURGE/Odd.YAML:1", StringComparison.Ordinal));
        problems.ShouldContain(p => p.Contains("SCOURGE_Nothing_", StringComparison.Ordinal) && p.Contains("SCOURGE/Odd.YAML:4", StringComparison.Ordinal));
        problems.ShouldContain(p => p.Contains("SCOURGE/Odd.YAML:10", StringComparison.Ordinal));
        problems.ShouldNotContain(p => p.Contains("Notes", StringComparison.Ordinal) || p.Contains("Deep", StringComparison.Ordinal));
    }

    private void Globals(string set, string stat, double? enable = null, double? min = null, double? max = null, double? bias = null)
    {
        foreach (var (field, value) in new[] { ("Enable", enable), ("Min", min), ("Max", max), ("Bias", bias) })
        {
            if (value is { } given)
            {
                _mod.Globals.Add(new GlobalFloat(_mod) { EditorID = $"SCOURGE_{set}_{stat}_{field}", Data = (float)given });
            }
        }
    }

    private Npc Npc(string editorId, Race race, Faction? faction = null, FormKey[]? keywords = null, bool female = false)
    {
        var npc = _mod.Npcs.AddNew(editorId);
        npc.Race.SetTo(race);
        if (faction is not null)
        {
            npc.Factions.Add(new RankPlacement { Faction = faction.ToLink<IFactionGetter>() });
        }
        if (keywords is not null)
        {
            npc.Keywords = [.. keywords.Select(k => k.ToLink<IKeywordGetter>())];
        }
        if (female)
        {
            npc.Flags |= Mutagen.Bethesda.Fallout4.Npc.Flag.Female;
        }
        return npc;
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _scourge, _mod);
        modlist.Binary["F4SE/Plugins/GLXRM_SCOURGE.dll"] = [];
        return modlist;
    }

    private static IRuntimeLayer Layer(TestModlist modlist) => BuiltPatchers.Open("scourge", modlist).RuntimeLayers.ShouldHaveSingleItem();

    private static Dictionary<NpcStat, (StatRange Range, string Source)> Ranges(TestModlist modlist, Npc npc) =>
        Layer(modlist).Expand(modlist.Context(npc)).Select(e => ((SetStatRange)e.Edit.Change, e.Source.ToString())).ToDictionary(e => e.Item1.Stat, e => (e.Item1.Range, e.Item2));

    [Fact]
    public void RangesAreOnlyPossibleOnceAKeywordTheNpcMayCarryDecidesAFilterOrLeavesTheNpcAlone()
    {
        Globals("Base", "Health", enable: 1, min: 1, max: 2);
        Globals("Lucky", "Health", max: 9);
        var lucky = _mod.Keywords.AddNew("Lucky");
        var other = _mod.Keywords.AddNew("Other");
        var npc = Npc("Settler", _human);
        var modlist = Modlist();
        const string Races = """
              Races:
                - EditorID: HumanRace
                  FormID: 1
                  Plugin: Wasteland.esp
            """;
        modlist.Files["SCOURGE/1.yaml"] = "First:\n  GlobalVariables:\n    String: Base\n" + Races;
        modlist.Files["SCOURGE/2.yaml"] = "Second:\n  GlobalVariables:\n    String: Lucky\n  Keywords:\n    - EditorID: Lucky\n      FormID: 0\n      Plugin: Wasteland.esp\n";
        var layer = Layer(modlist);
        IEnumerable<(string, double?)> Files(FormKey keyword) => layer.Matches(modlist.MayCarry(npc, keyword)).Select(m => (m.Source.Path, m.Roll?.Percent));

        Files(lucky.FormKey).ShouldBe([("SCOURGE/1.yaml", null), ("SCOURGE/2.yaml", 100)]);
        Files(other.FormKey).ShouldBe([("SCOURGE/1.yaml", null)]);
        Files(new FormKey(_scourge.ModKey, 0x100)).ShouldBe([("SCOURGE/1.yaml", 100)]);
        layer.Expand(modlist.MayCarry(npc, new FormKey(_scourge.ModKey, 0x100))).ShouldBeEmpty();
    }
}
