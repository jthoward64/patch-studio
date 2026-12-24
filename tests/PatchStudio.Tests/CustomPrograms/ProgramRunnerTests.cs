// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.Tools;
using PatchStudio.ViewModels.CustomPrograms;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.CustomPrograms;
using Shouldly;

namespace PatchStudio.Tests.CustomPrograms;

/// <summary>Programs of the user's run from the Layers panel, with scripts in their place.</summary>
public sealed class ProgramRunnerTests
{
    [Fact]
    public Task AProgramIsAddedRunIntoALayerAndRunAgainFromScratchAndFromTheLastResult() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        var plugin = new SkyrimMod(ModKey.FromFileName("Made.esp"), SkyrimRelease.SkyrimSE);
        plugin.Armors.GetOrAddAsOverride(cuirass).Name = "Made Cuirass";
        plugin.WriteToBinary(game.Tree.Path("Made.esp"));
        var program = Script(game, $"""cd "$1"; ls > "$(ls | wc -l).txt"; cp '{game.Tree.Path("Made.esp")}' .; exit 4""");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        IReadOnlyList<CustomProgram> kept = [];
        project.Programs = new(() => kept, p => kept = p) { Cache = game.Tree.Path("cache"), Host = f => new ShellHost(f) };
        using var choosing = project.AskPrograms.Programs.RegisterHandler(context =>
        {
            context.Input.Add.Execute().Subscribe();
            (context.Input.Selected!.Path, context.Input.Selected.Arguments) = (program, "{data}");
            context.Input.Check(run: true).ShouldBeTrue();
            context.SetOutput(true);
        });
        var asked = 0;
        using var using_ = project.AskPrograms.Plugins.RegisterHandler(context =>
        {
            asked++;
            context.Input.Rows.Single().IsRecords = true;
            context.SetOutput(true);
        });
        using var keeping = project.AskRerunKeep.RegisterHandler(context => context.SetOutput(true));
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsProgram);
        string[] Files() => [.. project.Session!.Project.Layers.Single(l => l.Id == Found()!.Id).Files.List.Keys.Order(StringComparer.Ordinal)];
        string Problems() => string.Join("; ", project.Problems);

        await project.Layers.AddProgram.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Found() is not null, "the layer", Problems).ConfigureAwait(true);

        (kept.Single(), asked).ShouldBe((new CustomProgram("program", program, "{data}"), 1));
        (Found()!.Name, Found()!.CanBuild, Found()!.Made).ShouldBe(("program", false, Formats.Format(Formats.LayersRunFrom, "program", kept[0].Version()!)));
        project.Session!.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldContain(new SetName("Made Cuirass"));
        Problems().ShouldBe(Formats.Format(Formats.ProgramExit, "program", 4));
        var first = Files();
        first.Length.ShouldBe(1);

        await project.Layers.RunFromLast.Execute(Found()!).ToTask().ConfigureAwait(true);
        Files().Length.ShouldBe(2);
        Files().ShouldContain(first[0]);
        asked.ShouldBe(1);

        await project.Layers.RunFromScratch.Execute(Found()!).ToTask().ConfigureAwait(true);
        Files().ShouldBe(first);
        project.Session!.Replay.AllOn[cuirass.FormKey].Select(e => e.Edit.Change).ShouldContain(new SetName("Made Cuirass"));

        // a stale one waits for the user
        await File.AppendAllTextAsync(program, "# newer\n", TestContext.Current.CancellationToken).ConfigureAwait(true);
        project.Session.StalenessOf(Found()!.Id).Stale.ShouldBeTrue();
        var run = project.Session.Project.Layers.Single(l => l.Id == Found()!.Id).Run;
        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);
        project.Session!.Project.Layers.Single(l => l.Id == Found()!.Id).Run.ShouldBeSameAs(run);
    });

    [Fact]
    public Task AProgramThatHandsOffKeepsItsFoldersUntilDoneAndWhatIsWrittenThereMeanwhileIsTheLayers() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var handed = game.Tree.Path("handed.txt");
        var program = Script(game, $"""echo "$1" > '{handed}'""");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        IReadOnlyList<CustomProgram> kept = [];
        project.Programs = new(() => kept, p => kept = p) { Cache = game.Tree.Path("cache"), Host = f => new ShellHost(f) };
        using var choosing = project.AskPrograms.Programs.RegisterHandler(context =>
        {
            context.Input.Add.Execute().Subscribe();
            (context.Input.Selected!.Path, context.Input.Selected.Arguments, context.Input.Selected.WaitForDone) = (program, "{output}", true);
            context.Input.Check(run: true).ShouldBeTrue();
            context.SetOutput(true);
        });
        using var keeping = project.AskRerunKeep.RegisterHandler(context => context.SetOutput(true));
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsProgram);
        string[] Files() => [.. project.Session!.Project.Layers.Single(l => l.Id == Found()!.Id).Files.List.Keys.Order(StringComparer.Ordinal)];
        string Problems() => string.Join("; ", project.Problems);
        async Task<string> Held()
        {
            await Ui.Until(() => project.Busy!.Shown?.Finish is not null, "waiting for Done", () => project.Busy!.Shown?.Text ?? "nothing shown").ConfigureAwait(true);
            project.Busy!.Shown!.Text.ShouldBe(Formats.Format(Formats.ProgramWaiting, "program"));
            return (await File.ReadAllTextAsync(handed, TestContext.Current.CancellationToken).ConfigureAwait(true)).Trim();
        }

        var adding = project.Layers.AddProgram.Execute().ToTask();
        var output = await Held().ConfigureAwait(true);
        Directory.Exists(output).ShouldBeTrue();
        await File.WriteAllTextAsync(Path.Combine(output, "hand.ini"), "[Edited]\n", TestContext.Current.CancellationToken).ConfigureAwait(true);
        Found().ShouldBeNull();
        project.Busy!.Shown!.Finish!.Execute(null);
        await adding.ConfigureAwait(true);

        await Ui.Until(() => Found() is not null, "the layer", Problems).ConfigureAwait(true);
        Files().ShouldBe(["hand.ini"]);
        kept.Single().WaitForDone.ShouldBeTrue();
        CustomTool.Of(project.Session!.Project.Layers.Single(l => l.Id == Found()!.Id).Run)!.WaitForDone.ShouldBeTrue();

        // stopped while it waits, the layer stays as it was
        File.Delete(handed);
        var rerunning = project.Layers.RunFromScratch.Execute(Found()!).ToTask();
        await Held().ConfigureAwait(true);
        project.Busy!.Shown!.Cancel!.Execute(null);
        await rerunning.ConfigureAwait(true);
        await Ui.Until(() => !project.Busy!.Working, "the run over").ConfigureAwait(true);
        Files().ShouldBe(["hand.ini"]);
    });

    [Fact]
    public Task AProgramOnlyTheProjectNamesIsShownAndRunsOnceAllowedAndIsAskedAboutAgainOnceItDiffers() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var ran = game.Tree.Path("ran.txt");
        var program = Script(game, $"""echo ran >> '{ran}'; echo a > "$1/a.ini" """);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        IReadOnlyList<CustomProgram> kept = [new("Mine", program, "{output}")];
        project.Programs = new(() => kept, p => kept = p) { Cache = game.Tree.Path("cache"), Host = f => new ShellHost(f) };
        using var choosing = project.AskPrograms.Programs.RegisterHandler(context => context.SetOutput(true));
        using var keeping = project.AskRerunKeep.RegisterHandler(context => context.SetOutput(true));
        var (asked, allowed) = (new List<string>(), false);
        using var asking = project.AskPrograms.Unknown.RegisterHandler(context =>
        {
            asked.Add(context.Input.Text);
            context.SetOutput(allowed);
        });
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsProgram);
        int Runs() => File.ReadAllLines(ran).Length;
        Task Rerun(bool last = false) => (last ? project.Layers.RunFromLast : project.Layers.RunFromScratch).Execute(Found()!).ToTask();

        await project.Layers.AddProgram.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Found() is not null, "the layer", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        await Rerun().ConfigureAwait(true);
        (Runs(), asked.Count).ShouldBe((2, 0));

        // as on another computer
        kept = [];
        await Rerun().ConfigureAwait(true);
        await Rerun(last: true).ConfigureAwait(true);
        (Runs(), asked.Count).ShouldBe((2, 2));
        asked.ShouldAllBe(t => t.Contains(program, StringComparison.Ordinal) && t.Contains("{output}", StringComparison.Ordinal));

        allowed = true;
        await Rerun().ConfigureAwait(true);
        await Rerun().ConfigureAwait(true);
        (Runs(), asked.Count).ShouldBe((4, 3));

        allowed = false;
        var id = Found()!.Id;
        var run = project.Session!.Project.Layers.Single(l => l.Id == id).Run!;
        await project.EditAsync(p => p with
        {
            Layers = [.. p.Layers.Select(l => l.Id != id ? l : l with { Run = run with { Settings = new Dictionary<string, object>(run.Settings) { ["arguments"] = "{output} \u202Eevil" } } })],
        }).ConfigureAwait(true);
        await Rerun().ConfigureAwait(true);
        (Runs(), asked.Count).ShouldBe((4, 4));
        asked[^1].ShouldContain("{output} \uFFFDevil");

        File.Delete(program);
        await Rerun().ConfigureAwait(true);
        asked.Count.ShouldBe(4);
        project.Problems.ShouldContain(Formats.Format(Formats.ProgramGone, "Mine", program));
    });

    [Fact]
    public Task ARunThatCannotStartWritesNothingOrIsDroppedLeavesNoLayerAndSaysWhy() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        new SkyrimMod(ModKey.FromFileName("Made.esp"), SkyrimRelease.SkyrimSE).WriteToBinary(game.Tree.Path("Made.esp"));
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        var layers = project.Session!.Project.Layers.Count;
        IReadOnlyList<CustomProgram> kept = [new("Mine", Script(game, "true"), "")];
        var cache = game.Tree.Path("cache");
        project.Programs = new(() => kept, p => kept = p) { Cache = cache, Host = f => new ShellHost(f) };
        using var choosing = project.AskPrograms.Programs.RegisterHandler(context => context.SetOutput(true));
        using var dropping = project.AskPrograms.Plugins.RegisterHandler(context => context.SetOutput(false));
        async Task<string> Told()
        {
            await project.Layers.AddProgram.Execute().ToTask().ConfigureAwait(true);
            project.Session!.Project.Layers.Count.ShouldBe(layers);
            return string.Join("; ", project.Problems);
        }

        (await Told().ConfigureAwait(true)).ShouldBe(Formats.Format(Formats.ToolNothing, "Mine"));
        using (ToolCache.Hold(cache, f => new ShellHost(f)))
        {
            (await Told().ConfigureAwait(true)).ShouldContain(Strings.ProgramBusy);
        }
        kept = [kept[0] with { Path = game.Tree.Path("gone") }];
        (await Told().ConfigureAwait(true)).ShouldContain(Formats.Format(Formats.ProgramGone, "Mine", game.Tree.Path("gone")));
        var before = project.Problems.Count;
        kept = [new("Mine", Script(game, $"""cp '{game.Tree.Path("Made.esp")}' "$1" """), "{output}")];
        await Told().ConfigureAwait(true);
        project.Problems.Count.ShouldBeLessThanOrEqualTo(before);
    });

    [Fact]
    public Task TheWindowAddsChecksAndRemovesPrograms() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var programs = new ProgramsViewModel([new("One", Environment.ProcessPath!, "-a", WaitForDone: true), new("Two", "/gone", "")]);
        var window = new ProgramsWindow(programs);
        window.Show();
        T Find<T>(string name) where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        await Ui.Until(() => Find<TextBox>("ProgramName").Text == "One", "the first").ConfigureAwait(true);
        Find<CheckBox>("ProgramWaitForDone").IsChecked.ShouldBe(true);
        Find<CheckBox>("ProgramWaitForDone").IsChecked = false;
        programs.Programs[0].WaitForDone.ShouldBeFalse();
        Find<CheckBox>("ProgramWaitForDone").IsChecked = true;

        programs.Check(run: true).ShouldBeTrue();
        programs.Selected = programs.Rows[1];
        (programs.Check(run: true), programs.Error).ShouldBe((false, Formats.Format(Formats.ProgramGone, "Two", "/gone")));
        programs.Check(run: false).ShouldBeTrue();
        programs.Add.Execute().Subscribe();
        (programs.Check(run: false), programs.Error).ShouldBe((false, Strings.ProgramsIncomplete));
        await Ui.Until(() => Find<TextBox>("ProgramPath").Text is null or "", "the new one").ConfigureAwait(true);
        Find<TextBox>("ProgramPath").Text = "/tools/One.exe";
        Find<TextBox>("ProgramName").Text.ShouldBe("One");
        (programs.Check(run: false), programs.Error).ShouldBe((false, Formats.Format(Formats.ProgramsTwice, "One")));
        programs.Remove.Execute().Subscribe();
        programs.Programs.Select(p => p.Name).ShouldBe(["One", "Two"]);
        programs.Remove.Execute().Subscribe();
        programs.Remove.Execute().Subscribe();
        await Ui.Until(() => !Find<Button>("Run").IsEffectivelyEnabled, "nothing to run").ConfigureAwait(true);
        programs.Check(run: false).ShouldBeTrue();
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task EachPluginIsKeptOrTakenAsPicked() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var uses = new Dictionary<string, PluginUse> { ["A.esp"] = PluginUse.File, ["B.esp"] = PluginUse.Records };
        var asked = new PluginUsesViewModel("Mine", uses);
        asked.Uses.ShouldBe(uses);
        var window = new PluginUsesWindow(asked);
        window.Show();
        RadioButton[] Picks() => [.. window.GetVisualDescendants().OfType<RadioButton>()];
        await Ui.Until(() => Picks().Length == 4, "the plugins").ConfigureAwait(true);
        Picks().Select(p => p.IsChecked).ShouldBe([true, false, false, true]);
        Picks()[1].IsChecked = true;
        asked.Uses.Values.ShouldBe([PluginUse.Records, PluginUse.Records]);
        Picks()[2].IsChecked = true;
        asked.Uses.Values.ShouldBe([PluginUse.Records, PluginUse.File]);
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    private static string Script(SkyrimMo2 game, string script)
    {
        game.Tree.File("tools/program", "#!/bin/sh\n" + script + "\n");
        return Sh.Runnable(game.Tree.Path("tools/program"));
    }
}
