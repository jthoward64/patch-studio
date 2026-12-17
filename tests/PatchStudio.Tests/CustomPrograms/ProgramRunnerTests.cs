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
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the program is a shell script");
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
        string Problems() => string.Join("; ", project.Problems.Select(p => p.Text));

        await project.Layers.AddProgram.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Found() is not null, "the layer", Problems).ConfigureAwait(true);

        (kept.Single(), asked).ShouldBe((new CustomProgram("program", program, "{data}"), 1));
        (Found()!.Name, Found()!.Reruns, Found()!.Made).ShouldBe(("program", false, Formats.Format(Formats.LayersRunFrom, "program", kept[0].Version()!)));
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
        await project.RerunStale.Execute().ToTask().ConfigureAwait(true);
        project.Session!.Project.Layers.Single(l => l.Id == Found()!.Id).Run.ShouldBeSameAs(run);
    });

    [Fact]
    public Task ARunThatCannotStartWritesNothingOrIsDroppedLeavesNoLayerAndSaysWhy() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the program is a shell script");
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
            return string.Join("; ", project.Problems.Select(p => p.Text));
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
        var programs = new ProgramsViewModel([new("One", Environment.ProcessPath!, "-a"), new("Two", "/gone", "")]);
        var window = new ProgramsWindow(programs);
        window.Show();
        T Find<T>(string name) where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        await Ui.Until(() => Find<TextBox>("ProgramName").Text == "One", "the first").ConfigureAwait(true);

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
        var path = game.Tree.Path("tools/program");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        return path;
    }
}
