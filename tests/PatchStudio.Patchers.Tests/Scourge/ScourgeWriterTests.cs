// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Scourge;

public sealed class ScourgeWriterTests
{
    private readonly Fallout4Mod _scourge = new(ModKey.FromFileName("SCOURGE.esp"), Fallout4Release.Fallout4);
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Pete's Wasteland.esp"), Fallout4Release.Fallout4);
    private readonly Race _human;
    private readonly Race _ghoul;

    public ScourgeWriterTests()
    {
        foreach (var id in Enumerable.Range(0x100, 13))
        {
            _scourge.Keywords.AddNew(new FormKey(_scourge.ModKey, (uint)id)).EditorID = $"SCOURGE_Exclude_{id:X}";
        }
        _human = _mod.Races.AddNew("HumanRace");
        _ghoul = _mod.Races.AddNew("GhoulRace");
        _ghoul.Name = "Ghoul";
    }

    [Fact]
    public void NpcsGivenTheSameRangesShareASetNamedFromTheirRaceUnlessAnotherSetSharesTheRaceAndEachSetGetsAFilterGlobalsAndAPage()
    {
        var raider = Npc("Raider", _human);
        var settler = Npc("Settler", _human);
        var boss = Npc("Boss", _human);
        var ghoul = Npc("Feral", _ghoul);
        var modlist = Modlist();
        using var output = new TempTree();

        var result = Write(modlist, output, "My Patch",
            (raider, new SetStatRange(NpcStat.Health, new StatRange(50, 80))),
            (settler, new SetStatRange(NpcStat.Health, new StatRange(50, 80))),
            (boss, new SetStatRange(NpcStat.Health, new StatRange(200, 400, 0.75, 2))),
            (ghoul, new SetStatRange(NpcStat.Scale, new StatRange(0.75, 1.25))));

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["My Patch - SCOURGE.esp", "SCOURGE/zz_My Patch.yaml", "MCM/Config/My Patch - SCOURGE/config.json"]);
        var yaml = output.Lines("SCOURGE/zz_My Patch.yaml");
        var names = yaml.Where(l => !l.StartsWith(' ', StringComparison.Ordinal) && l.EndsWith(':', StringComparison.Ordinal)).Select(l => l.TrimEnd(':')).ToList();
        names.Count.ShouldBe(3);
        names.ShouldContain("MyPatch_GhoulRace");
        names.Where(n => n != "MyPatch_GhoulRace").ShouldAllBe(n => n.Length == "MyPatch_".Length + 6 && n.StartsWith("MyPatch_", StringComparison.Ordinal));
        yaml.ShouldContain("    - EditorID: 'Raider'");
        yaml.ShouldContain("      Plugin: 'Pete''s Wasteland.esp'");
        yaml.Count(l => l.StartsWith("    - EditorID", StringComparison.Ordinal)).ShouldBe(4);
        yaml.ShouldContain("    Health:");
        yaml.ShouldContain("      Mult: 2");
        yaml.Count(l => l.Contains("Mult", StringComparison.Ordinal)).ShouldBe(1);
        using var plugin = Fallout4Mod.CreateFromBinaryOverlay(output.Path("My Patch - SCOURGE.esp"), Fallout4Release.Fallout4);
        plugin.ModHeader.MasterReferences.ShouldBeEmpty();
        var globals = plugin.Globals.Cast<IGlobalFloatGetter>().ToDictionary(g => g.EditorID!, g => g.Data);
        globals.Count.ShouldBe(12);
        globals["SCOURGE_MyPatch_GhoulRace_Scale_Enable"].ShouldBe(1);
        globals["SCOURGE_MyPatch_GhoulRace_Scale_Min"].ShouldBe(0.75f);
        globals["SCOURGE_MyPatch_GhoulRace_Scale_Bias"].ShouldBe(0.5f);
        var pages = JsonNode.Parse(File.ReadAllText(output.Path("MCM/Config/My Patch - SCOURGE/config.json")))!["pages"]!.AsArray();
        pages.Select(p => p!["pageDisplayName"]!.GetValue<string>()).ShouldBe(["HumanRace", "HumanRace", "Ghoul"], ignoreOrder: true);

        Layer(output).ShouldSatisfyAllConditions(
            l => l[raider.FormKey].ShouldBe(new Dictionary<NpcStat, StatRange> { [NpcStat.Health] = new(50, 80) }),
            l => l[settler.FormKey].ShouldBe(new Dictionary<NpcStat, StatRange> { [NpcStat.Health] = new(50, 80) }),
            l => l[boss.FormKey].ShouldBe(new Dictionary<NpcStat, StatRange> { [NpcStat.Health] = new(200, 400, 0.75, 2) }),
            l => l[ghoul.FormKey].ShouldBe(new Dictionary<NpcStat, StatRange> { [NpcStat.Scale] = new(0.75, 1.25) }));
    }

    [Fact]
    public void ItExpressesOnlyFloatValuesOnNpcsNoExclusionKeywordKeepsFromRollingTheStat()
    {
        var plain = Npc("Plain", _human);
        var excluded = Npc("Excluded", _human, new FormKey(_scourge.ModKey, 0x100));
        var noHealth = Npc("NoHealth", _human, new FormKey(_scourge.ModKey, 0x101 + (int)NpcStat.Health));
        var modlist = Modlist();
        var writer = BuiltPatchers.Open("scourge", modlist).Writers.ShouldHaveSingleItem();
        bool Can(Npc npc, NpcStat stat, StatRange range) => writer.CanExpress(new Edit(npc.FormKey, new SetStatRange(stat, range)), modlist.Context(npc));

        Can(plain, NpcStat.Health, new StatRange(50, 80, 0.25)).ShouldBeTrue();
        Can(plain, NpcStat.Health, new StatRange(50, 80.123456789)).ShouldBeFalse();
        Can(plain, NpcStat.Health, new StatRange(50, double.PositiveInfinity)).ShouldBeFalse();
        Can(excluded, NpcStat.Scale, new StatRange(1, 2)).ShouldBeFalse();
        Can(noHealth, NpcStat.Health, new StatRange(1, 2)).ShouldBeFalse();
        Can(noHealth, NpcStat.Scale, new StatRange(1, 2)).ShouldBeTrue();
        Can(noHealth, NpcStat.Health, new StatRange(1, 2, Enabled: false)).ShouldBeTrue();
        writer.CanExpress(new Edit(_human.FormKey, new SetStatRange(NpcStat.Health, new StatRange(1, 2))), modlist.Context(_human)).ShouldBeFalse();
    }

    [Fact]
    public void AnInstalledFileScourgeReadsAfterTheWrittenOneIsAProblem()
    {
        var raider = Npc("Raider", _human);
        var modlist = Modlist();
        modlist.Files["SCOURGE/01_Base.yaml"] = "";
        modlist.Files["SCOURGE/zzz_Early.yaml"] = "";
        modlist.Files["SCOURGE/~Late.yaml"] = "";
        using var output = new TempTree();

        var result = Write(modlist, output, "Out", (raider, new SetStatRange(NpcStat.Health, new StatRange(50, 80))));

        result.Problems.Select(p => p.ToString()).ShouldHaveSingleItem().ShouldContain("SCOURGE/~Late.yaml");
    }

    private static WriteResult Write(TestModlist modlist, TempTree output, string name, params (Npc Npc, SetStatRange Change)[] edits)
    {
        var writer = BuiltPatchers.Open("scourge", modlist).Writers.ShouldHaveSingleItem();
        var records = edits.Select(e => e.Npc).Distinct().Select(modlist.Context).ToDictionary(r => r.FormKey);
        Edit[] written = [.. edits.Select(e => new Edit(e.Npc.FormKey, e.Change))];
        written.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        return writer.Write(new WriteRequest(written, records, modlist, new FolderFiles(output.Root), name));
    }

    // what SCOURGE reads back with the written files installed
    private Dictionary<FormKey, Dictionary<NpcStat, StatRange>> Layer(TempTree output)
    {
        var plugin = Fallout4Mod.CreateFromBinary(output.Path("My Patch - SCOURGE.esp"), Fallout4Release.Fallout4);
        var installed = new TestModlist(GameRelease.Fallout4, _scourge, _mod, plugin);
        installed.Binary["F4SE/Plugins/GLXRM_SCOURGE.dll"] = [];
        installed.Files["SCOURGE/zz_My Patch.yaml"] = File.ReadAllText(output.Path("SCOURGE/zz_My Patch.yaml"));
        var layer = BuiltPatchers.Open("scourge", installed).RuntimeLayers.ShouldHaveSingleItem();
        return _mod.Npcs.ToDictionary(n => n.FormKey, n => layer.Expand(installed.Context(n)).Select(e => (SetStatRange)e.Edit.Change).ToDictionary(s => s.Stat, s => s.Range));
    }

    private Npc Npc(string editorId, Race race, params FormKey[] keywords)
    {
        var npc = _mod.Npcs.AddNew(editorId);
        npc.Race.SetTo(race);
        if (keywords.Length > 0)
        {
            npc.Keywords = [.. keywords.Select(k => k.ToLink<IKeywordGetter>())];
        }
        return npc;
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _scourge, _mod);
        modlist.Binary["F4SE/Plugins/GLXRM_SCOURGE.dll"] = [];
        return modlist;
    }
}
