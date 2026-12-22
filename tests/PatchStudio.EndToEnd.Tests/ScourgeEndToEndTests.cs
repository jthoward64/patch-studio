// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>The range SCOURGE's installed filters and Globals give an NPC's stat shows on the NPC with the filter giving it, and one set in a SCOURGE layer exports and reads back.</summary>
public sealed class ScourgeEndToEndTests
{
    [Fact]
    public void AnInstalledRangeShowsOnTheNpcWithItsFilter()
    {
        using var tree = new TempTree();
        Raider(tree);
        var session = Open(tree);

        var installed = session.Baseline(Npc(session)).ShouldHaveSingleItem();
        installed.Edit.Change.ShouldBe(new SetStatRange(NpcStat.Health, new StatRange(40, 90.5, 0.65, 1.25)));
        installed.Origin.ShouldBeOfType<RuntimeOrigin>().Rule.ShouldBe(new RuleSource("SCOURGE/Raiders.yaml", 1));
    }

    [Fact]
    public void ARangeSetInAScourgeLayerExportsAsAFilterGlobalsAndAMenuThatReadBackBesideTheInstalledOnes()
    {
        using var tree = new TempTree();
        var raider = Raider(tree);
        var session = Open(tree);
        session.AddLayer(_ => new RulesLayer("stats", "Stats", "scourge"));
        session.Do([new AddRule(new Edit(raider, new SetStatRange(NpcStat.Scale, new StatRange(0.75, 1.25))))]).Problems.ShouldBeEmpty();

        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");

        result.Problems.ShouldBeEmpty();
        string[] written = ["Out - SCOURGE.esp", "SCOURGE/zz_Out.yaml", "MCM/Config/Out - SCOURGE/config.json"];
        result.Files.Except(["meta.ini"]).ShouldBe(written, ignoreOrder: true);
        using var plugin = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out - SCOURGE.esp"), Fallout4Release.Fallout4);
        var globals = plugin.Globals.ToDictionary(g => g.FormKey.ID.ToString("X", System.Globalization.CultureInfo.InvariantCulture), g => g.EditorID);
        var page = JsonNode.Parse(File.ReadAllText(tree.Path("out/MCM/Config/Out - SCOURGE/config.json")))!["pages"]!.AsArray().ShouldHaveSingleItem()!;
        page["pageDisplayName"]!.GetValue<string>().ShouldBe("HumanRace");
        page["content"]![0]!["action"]!["params"]![0]!.GetValue<string>().ShouldBe("Out_HumanRace");
        page["content"]!.AsArray().Select(c => c!["valueOptions"]?["sourceForm"]?.GetValue<string>()).OfType<string>()
            .Select(f => globals[f["Out - SCOURGE.esp|".Length..]])
            .ShouldBe(["SCOURGE_Out_HumanRace_Health_Enable", "SCOURGE_Out_HumanRace_Health_Min", "SCOURGE_Out_HumanRace_Health_Max", "SCOURGE_Out_HumanRace_Health_Bias",
                "SCOURGE_Out_HumanRace_Scale_Enable", "SCOURGE_Out_HumanRace_Scale_Min", "SCOURGE_Out_HumanRace_Scale_Max", "SCOURGE_Out_HumanRace_Scale_Bias"]);
        foreach (var file in written)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(tree.Path($"game/Data/{file}"))!);
            File.Copy(tree.Path($"out/{file}"), tree.Path($"game/Data/{file}"));
        }
        var reopened = Open(tree, "*Out - SCOURGE.esp\n");
        var read = reopened.Baseline(Npc(reopened)).ToDictionary(b => ((SetStatRange)b.Edit.Change).Stat);
        read[NpcStat.Scale].Edit.Change.ShouldBe(new SetStatRange(NpcStat.Scale, new StatRange(0.75, 1.25)));
        read[NpcStat.Scale].Origin.ShouldBeOfType<RuntimeOrigin>().Rule.ShouldBe(new RuleSource("SCOURGE/zz_Out.yaml", 1));
        read[NpcStat.Health].Edit.Change.ShouldBe(new SetStatRange(NpcStat.Health, new StatRange(40, 90.5, 0.65, 1.25)));
        read.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ARangeSetInAScourgeLayerIsReadBackAsTheLayersOwnOverTheInstalledOnes()
    {
        using var tree = new TempTree();
        var raider = Raider(tree);
        var session = Open(tree);
        session.AddLayer(_ => new RulesLayer("stats", "Stats", "scourge"));

        session.Do([new AddRule(new Edit(raider, new SetStatRange(NpcStat.Scale, new StatRange(0.75, 1.25))))]).Problems.ShouldBeEmpty();
        await session.Settled().ConfigureAwait(true);

        var read = session.Baseline(Npc(session)).ToDictionary(b => ((SetStatRange)b.Edit.Change).Stat);
        read.Keys.ShouldBe([NpcStat.Scale, NpcStat.Health], ignoreOrder: true);
        read[NpcStat.Scale].Origin.ShouldBeOfType<LayerOrigin>().Layer.ShouldBe("stats");
        read[NpcStat.Health].Origin.ShouldBeOfType<RuntimeOrigin>().Rule.ShouldBe(new RuleSource("SCOURGE/Raiders.yaml", 1));
        session.Unused(["stats"], TestContext.Current.CancellationToken).Sum(u => u.ReadOtherwise).ShouldBe(0);
    }

    private static FormKey Raider(TempTree tree)
    {
        var mod = new Fallout4Mod(ModKey.FromFileName("Raiders.esp"), Fallout4Release.Fallout4);
        var race = mod.Races.AddNew("HumanRace");
        var raider = mod.Npcs.AddNew("Raider");
        raider.Race.SetTo(race);
        foreach (var (field, value) in new[] { ("Enable", 1f), ("Min", 40f), ("Max", 90.5f), ("Bias", 0.65f) })
        {
            mod.Globals.Add(new GlobalFloat(mod) { EditorID = $"SCOURGE_Raider_Health_{field}", Data = value });
        }
        tree.Dir("game/Data/F4SE/Plugins");
        tree.Dir("game/Data/SCOURGE");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        mod.WriteToBinary(tree.Path("game/Data/Raiders.esp"));
        File.WriteAllBytes(tree.Path("game/Data/F4SE/Plugins/GLXRM_SCOURGE.dll"), []);
        File.WriteAllText(tree.Path("game/Data/SCOURGE/Raiders.yaml"), $"""
            Raiders:
              GlobalVariables:
                String: Raider
              Races:
                - EditorID: NotLoaded
                  FormID: {race.FormKey.ID:X}
                  Plugin: Raiders.esp
              ActorValues:
                Health:
                  Mult: 1.25
            """);
        return raider.FormKey;
    }

    private static ProjectSession Open(TempTree tree, string more = "")
    {
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Raiders.esp\n" + more)));
        return new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
    }

    private static IRecordContext Npc(ProjectSession session)
    {
        var kind = session.Records.Kind("Npc");
        return session.Contexts(kind, session.Records.Catalog(kind).Records).Single();
    }
}
