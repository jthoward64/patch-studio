// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.Contract.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.DynDolod;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;
using PatchStudio.Views.DynDolod;
using Shouldly;

namespace PatchStudio.Tests.DynDolod;

/// <summary>DynDOLOD layers from the Layers panel: set up in PatchStudio and in DynDOLOD, run into a mod of the project's with its messages asked, and told
/// when out of date. The programs are scripts.</summary>
public sealed class LodRunnerTests
{
    [Fact]
    public Task ALayerIsAddedGeneratedAsksSetUpInDynDolodAndTellsWhyARunFailed() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Files("Detail", "meshes/lod/rock.nif", "rock");
        game.Files("Detail", "lodsettings/Tamriel.lod", "t");
        game.Files("Detail", "lodsettings/Other.lod", "o");
        var program = FakeDynDolod.Write(game.Tree);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.Layers.OffersLod.ShouldBeTrue();
        string? kept = null;
        project.DynDolod = new([]) { Programs = new(() => kept, p => kept = p), Cache = game.Tree.Path("cache"), Host = f => new ShellHost(f) };
        var grass = false;
        using var setting = project.AskDynDolod.Settings.RegisterHandler(context =>
        {
            context.Input.Options.Single(o => o.Name == Strings.LodGrass).IsOn = grass;
            context.SetOutput(true);
        });
        var asked = new List<string>();
        TimeSpan? ran = null;
        List<string>? logged = null;
        using var answering = project.AskDynDolod.Message.RegisterHandler(context =>
        {
            asked.Add(context.Input.Text);
            ran = project.Busy!.Ran;
            var log = project.Busy.Log!.Source;
            logged = [.. log.Lines.Select(l => ToolLogText.Short(l, log.Folders))];
            context.SetOutput("Ignore");
        });
        using var picking = project.AskProgram.RegisterHandler(context =>
        {
            context.Input.HasDownload.ShouldBeFalse();
            context.SetOutput(program);
        });
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        var told = new List<NoticeList>();
        using var telling = project.ShowNotice.RegisterHandler(context =>
        {
            told.Add(context.Input);
            context.SetOutput(System.Reactive.Unit.Default);
        });
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsDynDolod);
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found()?.Build}; {string.Join("; ", project.Problems)}");
        LodSettings Settings() => (LodSettings)project.Session!.Project.Layers.Single(l => l.Settings is LodSettings).Settings!;

        await project.Layers.AddDynDolod.Execute().ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt).ConfigureAwait(true);
        kept.ShouldBe(program);
        (Found()!.Retypes, Found()!.CanBuild).ShouldBe((false, true));

        game.Tree.File("ask", "");
        game.Tree.File("summary", "");
        await project.Layers.Build.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        asked.ShouldBe(["Old textures found"]);
        ran.ShouldNotBeNull();
        logged.ShouldBe([$"[00:00] Using Data Path: {Strings.ToolFolderData}{Path.DirectorySeparatorChar}", "[00:01] \tCreating rock"]);
        project.Busy!.Ran.ShouldBeNull();
        project.Busy.Log.ShouldBeNull();
        var row = told.ShouldHaveSingleItem().Rows.ShouldHaveSingleItem();
        (row.Text, row.Help, row.Page).ShouldBe((Punctuation.Labeled(Punctuation.Qualified("odd rock", Strings.LodMessageError), 1), Strings.LodMessageOtherHelp, LodMessageKinds.Index));
        row.Details.ShouldBe(["Error: odd rock"]);
        var link = told.Single().Link.ShouldNotBeNull();
        (link.Label, await File.ReadAllTextAsync(link.Target.LocalPath, TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe((Strings.LodOpenSummary, "index\n"));
        File.Exists(game.Tree.Path("MO2/mods/Test/meshes/terrain/rock.bto")).ShouldBeTrue();
        await project.Layers.Build.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        var reused = told.Last().Rows;
        reused[0].Text.ShouldStartWith(Strings.LodTexturesFrom[..Strings.LodTexturesFrom.IndexOf('{', StringComparison.Ordinal)]);
        reused[1].Details.ShouldBe(["Error: odd rock"]);

        File.Delete(game.Tree.Path("ask"));
        File.Delete(game.Tree.Path("summary"));
        grass = true;
        await project.Layers.SetLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(Strings.ToolOutOfDate).ConfigureAwait(true);
        Found()!.Build!.Reasons.ShouldBe(Strings.PgPatcherSettingsChanged);
        Settings().Options["DoGrass"].ShouldBe("1");

        game.Tree.File("saved.ini", "[DynDOLOD]\nPreset=Low\nDoGrass=0\nTamriel=1\nOther=0\n");
        game.Tree.File("close", "");
        await project.Layers.SetUpLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        (Settings().Quality, Settings().Options["DoGrass"], string.Join('|', Settings().Worlds!)).ShouldBe(("Low", "0", "Tamriel"));
        await Tagged(Strings.ToolOutOfDate).ConfigureAwait(true);
        File.Delete(game.Tree.Path("close"));
        await project.Layers.SetUpLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);

        project.Problems.ShouldBeEmpty();
        game.Tree.File("die", "");
        await project.Layers.Build.Execute(Found()!).ToTask().ConfigureAwait(true);
        project.Problems.ShouldContain(t => t.Contains("no large references", StringComparison.Ordinal));
    });

    [Fact]
    public Task TheWindowKeepsWhatDiffersFromThePresetAndAsksForAWorld() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var preset = new LodPreset(new Dictionary<string, string>
        {
            ["Preset"] = "Medium",
            ["UltraTreeLOD"] = "1",
            ["DoTreeLOD"] = "0",
            ["DoGrass"] = "0",
            ["DoDynamicLOD"] = "1",
            ["LoadCandles"] = "0",
            ["LoadFXGlow"] = "0",
            ["DoOcclusion"] = "1",
            ["DoSeasons"] = "0",
            ["Two"] = "0",
        }, ["a,b"]);
        new LodViewModel(preset, ["One", "Two"], LodSettings.Default).Settings.ShouldBe(LodSettings.Default);
        var before = new LodSettings { Worlds = ["Two"], Options = new Dictionary<string, string> { ["FakeLights"] = "1" }, Rules = ["mine,Level0"] };
        var settings = new LodViewModel(preset, ["One", "Two"], before);
        settings.Settings.ShouldBe(before);
        var window = new LodWindow(settings);
        window.Show();
        T Find<T>(string name)
            where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().Count() == 7, "the options").ConfigureAwait(true);
        Find<ComboBox>("Quality").SelectedItem.ShouldBe(settings.Qualities[0]);
        settings.Qualities[0].Name.ShouldBe(Formats.Format(Formats.LodQualityPreset, "Medium"));

        settings.Options.Single(o => o.Name == Strings.LodTrees).IsOn = false;
        settings.Settings.ShouldBe(before with { Options = new Dictionary<string, string> { ["FakeLights"] = "1", ["UltraTreeLOD"] = "0", ["DoTreeLOD"] = "1" } });
        settings.Options.Single(o => o.Name == Strings.LodTrees).IsOn = true;
        settings.Options.Single(o => o.Name == Strings.LodCandles).IsOn = true;
        settings.Settings.Rules.ShouldBeNull();
        settings.Options.Single(o => o.Name == Strings.LodCandles).IsOn = false;
        settings.Quality = settings.Qualities.Single(q => q.Quality == "High");
        settings.Settings.ShouldBe(before with { Quality = "High", Rules = null });

        settings.Worlds.None.Execute().Subscribe();
        Find<Button>("Use").IsEffectivelyEnabled.ShouldBeFalse();
        settings.Worlds.All.Execute().Subscribe();
        Find<Button>("Use").IsEffectivelyEnabled.ShouldBeTrue();
        settings.Settings.Worlds.ShouldBe(["One", "Two"]);

        window.GetVisualDescendants().OfType<TabControl>().Single().SelectedIndex = 1;
        await Ui.Until(() => window.GetVisualDescendants().OfType<RadioButton>().Any(), "the worlds").ConfigureAwait(true);
        Find<RadioButton>("Custom").IsChecked.ShouldBe(true);
        Find<ItemsControl>("Worlds").IsEffectivelyVisible.ShouldBeTrue();
        Find<RadioButton>("Told").IsChecked = true;
        Find<ItemsControl>("Worlds").IsEffectivelyVisible.ShouldBeFalse();
        settings.Settings.Worlds.ShouldBeNull();
        // the same worlds as the preset, but picked
        settings.Worlds.Worlds.Single(w => w.Name == "Two").IsOn = false;
        Find<RadioButton>("Custom").IsChecked = true;
        settings.Settings.Worlds.ShouldBe(["One"]);
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task GrassIsSuggestedByAGrassCacheLayerBelowAndALayerAboveIsToldToMove() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (program, grassProgram) = (FakeDynDolod.Write(game.Tree), FakeFasterNgio.Write(game.Tree));
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.DynDolod = new([]) { Programs = new(() => program, _ => { }), Grass = new(() => grassProgram, _ => { }), Cache = game.Tree.Path("cache"), GrassCache = game.Tree.Path("grass") };
        var notes = new List<string?>();
        SwitchHint? hint = null;
        using var setting = project.AskDynDolod.Settings.RegisterHandler(context =>
        {
            var grass = context.Input.Options.Single(o => o.Name == Strings.LodGrass);
            hint = grass.Hint;
            grass.IsOn = true;
            notes.Add(grass.Note);
            grass.IsOn = false;
            notes.Add(grass.Note);
            context.SetOutput(true);
        });
        using var growing = project.AskDynDolod.Grass.RegisterHandler(context => context.SetOutput(true));
        LayerRow Row(Func<LayerRow, bool> which) => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(which);

        await project.Layers.AddDynDolod.Execute().ToTask().ConfigureAwait(true);
        hint.ShouldBe(new SwitchHint(false, Strings.LodGrassNone));
        notes.ShouldBe([Strings.LodGrassNone, null]);

        await project.Layers.AddGrass.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Any(r => r.IsGrass), "the grass layer").ConfigureAwait(true);
        var grassName = project.Session!.Project.Layers.Single(l => l.Settings is GrassSettings).Name;
        await project.Layers.SetLod.Execute(Row(r => r.IsDynDolod)).ToTask().ConfigureAwait(true);
        hint.ShouldBe(new SwitchHint(false, Formats.Format(Formats.LodGrassAbove, grassName)));

        await project.Layers.MoveDown.Execute(Row(r => r.IsGrass)).ToTask().ConfigureAwait(true);
        notes.Clear();
        await project.Layers.SetLod.Execute(Row(r => r.IsDynDolod)).ToTask().ConfigureAwait(true);
        hint.ShouldBe(new SwitchHint(true, Strings.LodGrassFound));
        notes.ShouldBe([null, Strings.LodGrassFound]);
    });

    [Fact]
    public Task TheWindowShowsAHintUnderItsOptionWhileTheOptionDisagrees() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var preset = new LodPreset(new Dictionary<string, string> { ["DoGrass"] = "0" }, []);
        var settings = new LodViewModel(preset, ["One"], LodSettings.Default, new Dictionary<string, SwitchHint> { ["DoGrass"] = new(true, "found") });
        var window = new LodWindow(settings);
        window.Show();
        TextBlock? Shown() => window.GetVisualDescendants().OfType<TextBlock>().SingleOrDefault(t => t.Text == "found" && t.IsEffectivelyVisible);
        await Ui.Until(() => Shown() is not null, "the hint").ConfigureAwait(true);
        settings.Options.Single(o => o.Name == Strings.LodGrass).IsOn = true;
        await Ui.Until(() => Shown() is null, "the hint gone").ConfigureAwait(true);
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task GrassIsSuggestedByAGrassCacheInTheModlist() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Files("Grass Cache", "grass/Tamrielx0000y0000.cgid", "cache");
        var program = FakeDynDolod.Write(game.Tree);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.DynDolod = new([]) { Programs = new(() => program, _ => { }), Cache = game.Tree.Path("cache") };
        SwitchHint? hint = null;
        using var setting = project.AskDynDolod.Settings.RegisterHandler(context =>
        {
            hint = context.Input.Options.Single(o => o.Name == Strings.LodGrass).Hint;
            context.SetOutput(false);
        });

        await project.Layers.AddDynDolod.Execute().ToTask().ConfigureAwait(true);
        hint.ShouldBe(new SwitchHint(true, Strings.LodGrassFound));
    });

    [Fact]
    public Task AMessageIsAnsweredWithOneOfItsOwnButtonsOrStopsTheRun() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        foreach (var (button, answer) in new[] { ("Keep_old", "Keep_old"), (null, null) })
        {
            var owner = new Window();
            owner.Show();
            var window = new LodQuestionWindow(new LodQuestion("TexGen", "Old textures found", ["Ignore", "Keep_old"]));
            var shown = window.ShowDialog<string?>(owner);
            await Ui.Until(() => window.GetVisualDescendants().OfType<Button>().Count() == 3, "the answers").ConfigureAwait(true);
            window.Title.ShouldBe(Formats.Format(Formats.LodQuestionTitle, "TexGen"));
            var buttons = window.GetVisualDescendants().OfType<Button>().ToList();
            var pressed = button is null ? buttons.Single(b => b.Name == "Stop") : buttons.Single(b => b.Content is TextBlock text && text.Text == button);
            pressed.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            (await shown.ConfigureAwait(true)).ShouldBe(answer);
            owner.Close();
        }
        errors.Logged.ShouldBeEmpty();
    });
}
