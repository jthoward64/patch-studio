// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>The range SCOURGE's installed filters and Globals give an NPC's stat shows on the NPC with the filter giving it.</summary>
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

    private static void Raider(TempTree tree)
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
    }

    private static ProjectSession Open(TempTree tree)
    {
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Raiders.esp\n")));
        return new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
    }

    private static IRecordContext Npc(ProjectSession session)
    {
        var kind = session.Records.Kind("Npc");
        return session.Contexts(kind, session.Records.Catalog(kind).Records).Single();
    }
}
