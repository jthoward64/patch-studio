// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.PgPatcher;
using PatchStudio.Resources;
using PatchStudio.Tests.BodySlide;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.PgPatcher;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.PgPatcher;
using Shouldly;

namespace PatchStudio.Tests.PgPatcher;

/// <summary>PGPatcher layers from the Layers panel: set up, run into a mod of the project's, told when out of date, and why a run gave nothing. The program is
/// a script.</summary>
public sealed class PgPatcherRunnerTests
{
    [Fact]
    public Task ALayerIsAddedPatchedAndTellsWhenItsSettingsChangeAndWhyARunFailed() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Files("Rocks", "meshes/rock.nif", "rock");
        using var project = ProjectSetup.Open(game.Write(), options: SessionOptions.Default with { Caches = game.Tree.Path("caches") });
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.Layers.OffersPgPatcher.ShouldBeTrue();
        var script = Script(game);
        project.PgPatcher = new() { Program = new(Sh.Runnable(script)), Cache = game.Tree.Path("cache") };
        project.BodySlideCache = game.Tree.Path("outfits");
        var lighting = true;
        using var setting = project.AskPgPatcher.Settings.RegisterHandler(context =>
        {
            context.Input.Options.Single(o => o.Option == MeshOption.FixMeshLighting).IsOn = lighting;
            context.SetOutput(true);
        });
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        var told = new List<NoticeList>();
        using var telling = project.ShowNotice.RegisterHandler(context =>
        {
            told.Add(context.Input);
            context.SetOutput(System.Reactive.Unit.Default);
        });
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsPgPatcher);
        LayerRow Row() => Found()!;
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found()?.Build}; {string.Join("; ", project.Problems)}");

        await project.Layers.AddPgPatcher.Execute().ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt).ConfigureAwait(true);
        (Row().Retypes, Row().CanBuild).ShouldBe((false, true));

        await project.Layers.Build.Execute(Row()).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        var mesh = game.Tree.Path("MO2/mods/Test/meshes/rock.nif");
        (await File.ReadAllTextAsync(mesh, TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe("fresh\n");
        told.ShouldHaveSingleItem().Rows.Select(r => r.Text).ShouldBe(["Unable to process texture: a.dds"]);
        Row().Below.ShouldNotBeNull();

        lighting = false;
        await project.Layers.SetPatching.Execute(Row()).ToTask().ConfigureAwait(true);
        await Tagged(Strings.ToolOutOfDate).ConfigureAwait(true);
        Row().Build!.Reasons.ShouldBe(Strings.PgPatcherSettingsChanged);
        game.Tree.File("refuse", "");
        await project.Layers.Build.Execute(Row()).ToTask().ConfigureAwait(true);
        project.Problems.ShouldContain(t => t.Contains("no good", StringComparison.Ordinal));
        File.Delete(game.Tree.Path("refuse"));

        await project.Layers.Build.Execute(Row()).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        (await File.ReadAllTextAsync(mesh, TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe("update\n");
        await project.Layers.PatchFresh.Execute(Row()).ToTask().ConfigureAwait(true);
        (await File.ReadAllTextAsync(mesh, TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe("fresh\n");

        await File.AppendAllTextAsync(script, "\n# another version", TestContext.Current.CancellationToken).ConfigureAwait(true);
        project.Layers.Refresh();
        await Ui.Until(() => Row().IsStale, "the new version told").ConfigureAwait(true);
        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Row().IsStale, "the layer run again", () => Row().Stale ?? "").ConfigureAwait(true);
    });

    [Fact]
    public Task BuildAllGoesOnPastAnOutfitThatCannotBeBuiltAndTheLayerNamesIt() => Headless.Run(async () =>
    {
        // its mesh is no mesh
        using var game = BodySlideGame.Make();
        game.Files("Rocks", "meshes/rock.nif", "rock");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.PgPatcher = new() { Program = new(Sh.Runnable(Script(game))), Cache = game.Tree.Path("cache") };
        project.BodySlideCache = game.Tree.Path("outfits");
        using var setting = project.AskPgPatcher.Settings.RegisterHandler(context => context.SetOutput(true));
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        List<string> told = [];
        using var telling = project.ShowNotice.RegisterHandler(context =>
        {
            told.AddRange([.. context.Input.Rows.Concat(context.Input.Sections?.SelectMany(s => s.Notices).SelectMany(n => n.Rows) ?? []).Select(r => r.Text)]);
            context.SetOutput(System.Reactive.Unit.Default);
        });
        LayerRow? Found(Func<LayerRow, bool> which) => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(which);
        Task Tagged(Func<LayerRow, bool> which, string? tag) =>
            Ui.Until(() => Found(which)?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found(which)?.Build}; {string.Join("; ", project.Problems)}");
        await project.Layers.AddBodySlide.Execute().ToTask().ConfigureAwait(true);
        var outfits = project.Session!.Project.Layers.Single(l => l.Settings is OutfitChoices).Id;
        await project.EditAsync(p => LayerOperations.Choose(p, outfits, new OutfitChoices { Preset = new("p.xml", "Slim"), Outfits = new HashSet<OutfitId> { new("boots.osp", "Boots") } })).ConfigureAwait(true);
        await project.Layers.AddPgPatcher.Execute().ToTask().ConfigureAwait(true);

        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);

        await Tagged(r => r.IsBodySlide, Strings.LayerNotBuilt).ConfigureAwait(true);
        await Tagged(r => r.IsPgPatcher, null).ConfigureAwait(true);
        told.ShouldContain("Boots: not patched, as the outfit could not be built");

        File.Copy(Path.Combine(AppContext.BaseDirectory, "assets/skyrimse/outfits/guard/cuirassf_1.nif"), game.Tree.Path("MO2/mods/Earlier/CalienteTools/BodySlide/ShapeData/S/s.nif"), overwrite: true);
        told.Clear();
        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);
        await Tagged(r => r.IsBodySlide, null).ConfigureAwait(true);
        await Tagged(r => r.IsPgPatcher, null).ConfigureAwait(true);
        told.ShouldNotContain(t => t.StartsWith("Boots", StringComparison.Ordinal));
        project.Problems.ShouldBeEmpty();
    });

    [Fact]
    public Task SwitchingALayerOffKeepsItsMeshesAndClearingOrDeletingItAsksWithTheirSizeFirst() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Files("Rocks", "meshes/rock.nif", "rock");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.PgPatcher = new() { Program = new(Sh.Runnable(Script(game))), Cache = game.Tree.Path("cache") };
        project.BodySlideCache = game.Tree.Path("outfits");
        using var setting = project.AskPgPatcher.Settings.RegisterHandler(context => context.SetOutput(true));
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        using var telling = project.ShowNotice.RegisterHandler(context => context.SetOutput(System.Reactive.Unit.Default));
        var (asked, answer) = (new List<Confirmation>(), false);
        using var asking = project.Layers.AskDeleteBuilt.RegisterHandler(context =>
        {
            asked.Add(context.Input);
            context.SetOutput(answer);
        });
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsPgPatcher);
        LayerRow Row() => Found()!;
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => string.Join("; ", project.Problems));
        var mod = game.Tree.Path("MO2/mods/Test");
        var mesh = Path.Combine(mod, "meshes/rock.nif");
        void Export() => ExportRun.Write(project.Session!, ExportFormat.Plugin, new ExportFolder(mod)).Complete.ShouldBeTrue();

        await project.Layers.AddPgPatcher.Execute().ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt).ConfigureAwait(true);
        Row().HasBuiltFiles.ShouldBeFalse();
        await project.Layers.ClearBuilt.Execute(Row()).ToTask().ConfigureAwait(true);
        asked.ShouldBeEmpty();
        await project.Layers.Build.Execute(Row()).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        Row().HasBuiltFiles.ShouldBeTrue();

        Row().IsEnabled = false;
        await Ui.Until(() => project.Session!.Project.Enabled(project.Session.LayerOrder).All(l => l.Settings is not MeshPatching), "the layer off").ConfigureAwait(true);
        Export();
        File.Exists(mesh).ShouldBeFalse();
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        File.Exists(mesh).ShouldBeTrue();

        await project.Layers.Delete.Execute(Row()).ToTask().ConfigureAwait(true);
        asked.ShouldHaveSingleItem().Text.ShouldBe(Formats.Format(Formats.LayersDeleteIntro, Row().Name, SizeText.Of(1)));
        await project.Layers.ClearBuilt.Execute(Row()).ToTask().ConfigureAwait(true);
        asked.Count.ShouldBe(2);
        File.Exists(mesh).ShouldBeTrue();

        answer = true;
        await project.Layers.ClearBuilt.Execute(Row()).ToTask().ConfigureAwait(true);
        await Tagged(Strings.LayerNotBuilt).ConfigureAwait(true);
        File.Exists(mesh).ShouldBeFalse();
        Row().HasBuiltFiles.ShouldBeFalse();
        await project.Layers.Delete.Execute(Row()).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Found() is null, "the layer deleted").ConfigureAwait(true);
        asked.Count.ShouldBe(3);
    });

    [Fact]
    public Task TheWindowKeepsWhatDiffersFromPgPatchersOwnAndAsksForWholeExceptions() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var before = new MeshPatching { Only = ["meshes/a/*"], Mods = [new("Gone", ModPlace.Ignored)] };
        var settings = new PgPatcherViewModel(["A", "B"], before);
        settings.Patching.ShouldBe(before);
        new PgPatcherViewModel([], MeshPatching.Default).Patching.ShouldBe(MeshPatching.Default);
        var window = new PgPatcherWindow(settings);
        window.Show();
        var tabs = window.GetVisualDescendants().OfType<TabControl>().Single();
        T Find<T>(string name)
            where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

        await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().Count() == Enum.GetValues<MeshOption>().Length, "the switches").ConfigureAwait(true);
        var boxes = window.GetVisualDescendants().OfType<CheckBox>().ToDictionary(c => (string)c.Content!);
        boxes[Strings.PgPatcherUpgrade].IsEnabled.ShouldBeTrue();
        boxes[Strings.PgPatcherParallax].IsChecked = false;
        boxes[Strings.PgPatcherUpgrade].IsEnabled.ShouldBeFalse();
        tabs.SelectedIndex = 1;
        await Ui.Until(() => window.GetVisualDescendants().OfType<TextBox>().Any(t => t.Name == "Never"), "the meshes").ConfigureAwait(true);
        Find<TextBox>("Never").Text.ShouldBe(string.Join('\n', MeshDefaults.Never));
        Find<TextBox>("Never").Text = " b.nif \n\nB.nif\n";
        Find<TextBox>("Only").Text = "";
        tabs.SelectedIndex = 2;
        await Ui.Until(() => window.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "AddMod"), "the exceptions").ConfigureAwait(true);
        settings.AddMod.Execute().Subscribe();
        Find<Button>("Use").IsEnabled.ShouldBeFalse();
        Find<TextBlock>("Problem").Text.ShouldBe(Strings.PgPatcherModIncomplete);
        (settings.Mods[1].Mod, settings.Mods[1].Other) = ("A", "A");
        settings.CanSave.ShouldBeFalse();
        settings.Mods[1].Other = "B";
        Find<Button>("Use").IsEnabled.ShouldBeTrue();
        settings.AddMod.Execute().Subscribe();
        (settings.Mods[2].Mod, settings.Mods[2].Place) = ("A", settings.Mods[2].Places[2]);
        settings.Problem.ShouldBe(Formats.Format(Formats.PgPatcherModTwice, "A"));
        settings.Mods[2].Remove.Execute().Subscribe();

        settings.Patching.ShouldBe(new MeshPatching
        {
            Options = new Dictionary<MeshOption, bool> { [MeshOption.Parallax] = false },
            Never = ["b.nif"],
            Mods = [new("Gone", ModPlace.Ignored), new("A", ModPlace.Above, "B")],
        });
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    // patches every mesh with whether it updated, as pgtools run would
    private static string Script(SkyrimMo2 game) => game.Tree.File("apps/PGPatcher/pgtools", $$"""
        #!/bin/sh
        mode=fresh
        for a; do
          [ "$last" = --cfg ] && cfg=$a; [ "$last" = --log ] && log=$a; [ "$a" = --update ] && mode=update; last=$a
        done
        out=$(grep -o '"dir":"[^"]*"' "$cfg/settings.json" | tail -1 | cut -d'"' -f4)
        [ -e '{{game.Tree.Path("refuse")}}' ] && { echo "[2026-01-01 00:00:00.000] [critical] no good"; exit 1; }
        mkdir -p "$out/meshes"; echo "$mode" > "$out/meshes/rock.nif"
        echo "[2026-01-01 00:00:00.000] [error] Unable to process texture: a.dds" >> "$log/PGPatcher.log"
        echo "[2026-01-01 00:00:00.000] [info] PGPatcher took 1 seconds to complete" >> "$log/PGPatcher.log"
        """);
}
