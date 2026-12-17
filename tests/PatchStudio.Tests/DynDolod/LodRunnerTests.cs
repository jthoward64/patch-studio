// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.DynDolod;
using PatchStudio.ViewModels.Projects;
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
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the programs are shell scripts");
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
        using var answering = project.AskDynDolod.Message.RegisterHandler(context =>
        {
            asked.Add(context.Input.Text);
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
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found()?.Build}; {string.Join("; ", project.Problems.Select(p => p.Text))}");
        LodSettings Settings() => project.Session!.Project.Layers.Single(l => l.Lod is not null).Lod!;

        await project.Layers.AddDynDolod.Execute().ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt).ConfigureAwait(true);
        kept.ShouldBe(program);
        (Found()!.Retypes, Found()!.Reruns).ShouldBe((false, false));

        game.Tree.File("ask", "");
        await project.Layers.GenerateLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        asked.ShouldBe(["Old textures found"]);
        told.ShouldHaveSingleItem().Lines.ShouldBe(["Error: odd rock"]);
        File.Exists(game.Tree.Path("MO2/mods/Test/meshes/terrain/rock.bto")).ShouldBeTrue();

        File.Delete(game.Tree.Path("ask"));
        grass = true;
        await project.Layers.SetLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(Strings.PgPatcherOutOfDate).ConfigureAwait(true);
        Found()!.Build!.Reasons.ShouldBe(Strings.PgPatcherSettingsChanged);
        Settings().Options["DoGrass"].ShouldBe("1");

        game.Tree.File("saved.ini", "[DynDOLOD]\nPreset=Low\nDoGrass=0\nTamriel=1\nOther=0\n");
        game.Tree.File("close", "");
        await project.Layers.SetUpLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        (Settings().Quality, Settings().Options["DoGrass"], string.Join('|', Settings().Worlds!)).ShouldBe(("Low", "0", "Tamriel"));
        await Tagged(Strings.PgPatcherOutOfDate).ConfigureAwait(true);
        File.Delete(game.Tree.Path("close"));
        await project.Layers.SetUpLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);

        project.Problems.ShouldBeEmpty();
        game.Tree.File("die", "");
        await project.Layers.GenerateLod.Execute(Found()!).ToTask().ConfigureAwait(true);
        project.Problems.Select(p => p.Text).ShouldContain(t => t.Contains("no large references", StringComparison.Ordinal));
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
