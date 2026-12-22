// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Tests.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class StatRangeCardTests
{
    [Fact]
    public Task ARangeTypedOnAnNpcsCardIsAnEditThatExportsForScourgeKeepingTheRangesItsInstalledFiltersGive() => Headless.Run(async () =>
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            using var tree = new TempTree();
            var raider = Game(tree);
            var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Raiders.esp\n")));
            using var project = ProjectSetup.Open(modlist);
            await Ui.Until(() => project.Session is not null && project.Records?.Kinds.Any(k => k.Name == "Npc") == true, "the project to open").ConfigureAwait(true);
            project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Npc");
            await Ui.Until(() => project.Records.Rows is [{ Record.FormKey: var listed }] && listed == raider, "the raider to be listed").ConfigureAwait(true);
            ProjectSetup.Select(project, [.. project.Records!.Rows]);
            using var handler = project.AskLayer.RegisterHandler(context =>
            {
                context.Input.Selected = context.Input.Options.Single(o => o.Target?.Id == "scourge");
                context.SetOutput(true);
            });
            var card = project.Traits!.Record;
            await Ui.Until(() => card.HasStatRanges, "the stat ranges").ConfigureAwait(true);
            var health = card.StatRanges.Single(s => s.Stat == NpcStat.Health);
            var scale = card.StatRanges.Single(s => s.Stat == NpcStat.Scale);

            (health.Min, health.Max, scale.Min, scale.Max).ShouldBe(("", "", "", ""));
            (scale.Min, scale.Max) = ("0.75", "1.25");
            await scale.Commit.Execute().ToTask().ConfigureAwait(true);

            project.Session!.Replay.Written.Select(w => (w.Layer.Framework, w.Edit.Edit)).ShouldBe([("scourge", new Edit(raider, new SetStatRange(NpcStat.Scale, new StatRange(0.75, 1.25))))]);
            project.Session.Replay.Edits.ShouldBeEmpty();
            var result = project.Session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");
            result.Problems.ShouldBeEmpty();
            result.Files.ShouldContain("SCOURGE/zz_Out.yaml");
            result.Files.ShouldContain("Out - SCOURGE.esp");
            var yaml = await File.ReadAllLinesAsync(tree.Path("out/SCOURGE/zz_Out.yaml"), TestContext.Current.CancellationToken).ConfigureAwait(true);
            yaml.ShouldContain("    Health:");
            yaml.ShouldContain("      Mult: 1.25");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    });

    private static FormKey Game(TempTree tree)
    {
        tree.Dir("game/Data/F4SE/Plugins");
        tree.Dir("game/Data/SCOURGE");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var mod = new Fallout4Mod(ModKey.FromFileName("Raiders.esp"), Fallout4Release.Fallout4);
        var race = mod.Races.AddNew("HumanRace");
        var raider = mod.Npcs.AddNew("Raider");
        raider.Race.SetTo(race);
        foreach (var (field, value) in new[] { ("Enable", 1f), ("Min", 40f), ("Max", 90.5f), ("Bias", 0.65f) })
        {
            mod.Globals.Add(new GlobalFloat(mod) { EditorID = $"SCOURGE_Raider_Health_{field}", Data = value });
        }
        mod.WriteToBinary(tree.Path("game/Data/Raiders.esp"));
        File.WriteAllBytes(tree.Path("game/Data/F4SE/Plugins/GLXRM_SCOURGE.dll"), []);
        File.WriteAllText(tree.Path("game/Data/SCOURGE/Raiders.yaml"), $"""
            Raiders:
              GlobalVariables:
                String: Raider
              Races:
                - FormID: {race.FormKey.ID:X}
                  Plugin: Raiders.esp
              ActorValues:
                Health:
                  Mult: 1.25
            """);
        return raider.FormKey;
    }
}
