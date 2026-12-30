// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class StatRangeCardTests
{
    [Fact]
    public Task ARangeTypedOnAnNpcsCardShowsBesideWhatInstalledFiltersGiveInGameAndExportsWithIt() => Headless.Run(async () =>
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            using var tree = new TempTree();
            var raider = Game(tree);
            var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*SCOURGE.esp\n*Raiders.esp\n")));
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

            health.InGame.ShouldBe("In game: 60 to 135.75, bias 0.65 (SCOURGE/Raiders.yaml:1)");
            health.InGameTip.ShouldBe("Includes this range's multiplier (1.25) and the framework's multiplier for every NPC (1.2)");
            (scale.InGame, scale.InGameTip).ShouldBe((null, null));
            (health.Min, health.Max, scale.Min, scale.Max).ShouldBe(("", "", "", ""));
            (scale.Min, scale.Max) = ("0.75", "1.25");
            await scale.Commit.Execute().ToTask().ConfigureAwait(true);

            project.Session!.Replay.Written.Select(w => (w.Layer.Framework, w.Edit.Edit)).ShouldBe([("scourge", new Edit(raider, new SetStatRange(NpcStat.Scale, new StatRange(0.75, 1.25))))]);
            project.Session.Replay.Edits.ShouldBeEmpty();
            await Ui.Until(() => scale.InGame is not null, "the range typed to be read back").ConfigureAwait(true);
            scale.InGame.ShouldBe("In game: 0.75 to 1.25, bias 0.5 (Project)");
            health.InGame.ShouldBe("In game: 60 to 135.75, bias 0.65 (SCOURGE/Raiders.yaml:1)");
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

    [Fact]
    public Task ARangeTypedAndNotEnteredIsSetOnItsNpcOnceTheSelectionMovesOnAndTheRowIsEmptied() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var raider = Game(tree);
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*SCOURGE.esp\n*Raiders.esp\n")));
        using var project = ProjectSetup.Open(modlist);
        await Ui.Until(() => project.Session is not null && project.Records?.Kinds.Any(k => k.Name == "Npc") == true, "the project to open").ConfigureAwait(true);
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Npc");
        await Ui.Until(() => project.Records.Rows is [{ Record.FormKey: var listed }] && listed == raider, "the raider to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records.Rows]);
        using var handler = project.AskLayer.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Options.Single(o => o.Target?.Id == "scourge");
            context.SetOutput(true);
        });
        var card = project.Traits!.Record;
        await Ui.Until(() => card.HasStatRanges, "the stat ranges").ConfigureAwait(true);
        var health = card.StatRanges.Single(s => s.Stat == NpcStat.Health);
        (health.Min, health.Max) = ("10", "20");

        project.Records.SelectedRows = [];

        await Ui.Until(() => project.Session!.Replay.Written.Count > 0, "the range to be set").ConfigureAwait(true);
        await Ui.Until(() => !card.HasSelection, "nothing selected").ConfigureAwait(true);
        project.Session!.Replay.Written.Select(w => w.Edit.Edit).ShouldBe([new Edit(raider, new SetStatRange(NpcStat.Health, new StatRange(10, 20)))]);
        (health.Min, health.Max).ShouldBe(("", ""));
    });

    [Fact]
    public void RecordsRolledFromDifferentRangesShowAsMixedAndAStatKeptFromRollingSaysSoWithItsFilter()
    {
        var stat = new StatRangeViewModel(NpcStat.Health, _ => Task.FromResult(true));
        var off = new StatRoll(new StatRange(1, 2, Enabled: false), 1, new RuleSource("SCOURGE/Off.yaml", 3));

        stat.ShowRolled(new HashSet<StatRoll?> { off });
        (stat.InGame, stat.InGameTip).ShouldBe(("In game: not rolled (SCOURGE/Off.yaml:3)", null));
        stat.ShowRolled(new HashSet<StatRoll?> { off, null });
        (stat.InGame, stat.InGameTip).ShouldBe(("In game: Mixed", null));
        stat.ShowRolled(new HashSet<StatRoll?> { null });
        stat.InGame.ShouldBeNull();
    }

    private static FormKey Game(TempTree tree)
    {
        tree.Dir("game/Data/F4SE/Plugins");
        tree.Dir("game/Data/SCOURGE");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var scourge = new Fallout4Mod(ModKey.FromFileName("SCOURGE.esp"), Fallout4Release.Fallout4);
        scourge.Globals.Add(new GlobalFloat(new FormKey(scourge.ModKey, 0x5), Fallout4Release.Fallout4) { EditorID = "SCOURGE_Health_Mult", Data = 1.2f });
        scourge.WriteToBinary(tree.Path("game/Data/SCOURGE.esp"), new BinaryWriteParameters { LowerRangeDisallowedHandler = new NoCheckIfLowerRangeDisallowed() });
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
