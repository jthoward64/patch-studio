// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.BodySlide;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.BodySlide;
using Shouldly;

namespace PatchStudio.Tests.BodySlide;

/// <summary>BodySlide layers from the Layers panel: outfits chosen, conflicts settled, built into a mod of the project's, and told when out of date. The program is a script.</summary>
public sealed class BodySlideRunnerTests
{
    [Fact]
    public Task OutfitsAreChosenBuiltIntoAModAndTheirLayerTellsWhatIsMissing() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "BodySlide is a shell script");
        using var game = BodySlideGame.Make();
        // someone else's mod of the project's name
        game.Files("Test", "readme.txt", "theirs");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.BodySlideCache = game.Tree.Path("cache");
        string? kept = null;
        project.BodySlidePrograms = new(() => kept, p => kept = p);
        using var choosing = project.AskBodySlide.Choices.RegisterHandler(context =>
        {
            context.Input.Groups.Single(g => g.Name == "All").IsChosen = true;
            context.Input.Preset = context.Input.Presets.Single();
            context.SetOutput(true);
        });
        var (asked, allowed) = (new List<Confirmation>(), false);
        using var making = project.AskBodySlide.NewMod.RegisterHandler(context =>
        {
            asked.Add(context.Input);
            context.SetOutput(allowed);
        });
        // one is found where a mod manager is installed, so the one given here is kept only on computers without
        using var picking = project.AskBodySlide.Program.RegisterHandler(context => context.SetOutput(Script(game)));
        kept = Script(game);
        LayerRow? Row() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsBodySlide);

        await project.Layers.AddBodySlide.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => Row()?.Build?.Tag == Strings.BodySlideNotBuilt, "the layer not built", () => Row()?.Build?.ToString() ?? "no row").ConfigureAwait(true);
        Row()!.Retypes.ShouldBeFalse();
        Row()!.Build!.Reasons!.ShouldContain(Formats.Format(Formats.BodySlideTied, "meshes/dress", 2));
        await project.Layers.BuildOutfits.Execute().ToTask().ConfigureAwait(true);
        project.Session!.BuiltFolder.ShouldBeNull();

        allowed = true;
        await project.Layers.BuildOutfits.Execute().ToTask().ConfigureAwait(true);

        var mod = game.Tree.Path("MO2/mods/Test 2");
        asked.Count.ShouldBe(2);
        (await File.ReadAllTextAsync(Path.Combine(mod, "meshes/boots_0.nif"), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe("built\n", string.Join("; ", project.Problems.Select(p => p.Text)));
        await Ui.Until(() => Row()?.Build?.Tag == Strings.BodySlideIncomplete, "the conflict left", () => Row()?.Build?.ToString() ?? "").ConfigureAwait(true);
        using var settling = project.AskBodySlide.Choices.RegisterHandler(async context =>
        {
            await context.Input.SettleTies.Execute().ToTask().ConfigureAwait(true);
            context.SetOutput(true);
        });
        await project.Layers.ChooseOutfits.Execute(Row()!).ToTask().ConfigureAwait(true);
        project.Session!.Project.Layers.Single(l => l.Outfits is not null).Outfits!.Outfits.ShouldBe([new OutfitId("later.osp", "Dress")]);
        await Ui.Until(() => Row()?.Build?.Tag == Strings.BodySlideOutOfDate, "the layer out of date", () => Row()?.Build?.ToString() ?? "").ConfigureAwait(true);

        await project.Layers.BuildOutfits.Execute().ToTask().ConfigureAwait(true);

        asked.Count.ShouldBe(2);
        await Ui.Until(() => Row()?.Build is { Tag: null }, "the layer built", () => Row()?.Build?.ToString() ?? "").ConfigureAwait(true);
        Row()!.Below.ShouldBe(Formats.Format(Formats.BodySlideDetail, 2, 2));
        ExportedMods.ProjectOf(mod).ShouldBe(project.Session!.Project.Id);
        Directory.GetFiles(game.Tree.Path("MO2/mods/Test")).ShouldHaveSingleItem();
    });

    [Fact]
    public Task TheWindowShowsChoicesConflictsAndZapsAndChangesThem() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = BodySlideGame.Make();
        var data = GameData.Load(game.Write().Open().Source);
        var choices = new BodySlideViewModel(data, BodySlideData.Of(data), OutfitChoices.None);
        var window = new BodySlideWindow(choices);
        window.Show();
        T Find<T>(string name)
            where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        // a tab's controls are made once it is shown
        bool Shown<T>(string list)
            where T : Control => window.GetVisualDescendants().OfType<ItemsControl>().Any(c => c.Name == list && c.GetVisualDescendants().OfType<T>().Any());

        await Ui.Until(() => Shown<CheckBox>("Groups"), "the groups").ConfigureAwait(true);
        choices.Problems.ShouldBeEmpty();
        Find<ListBox>("Groups").GetVisualDescendants().OfType<CheckBox>().Single().IsChecked = true;
        choices.Choices.Groups.ShouldBe(["All"]);
        choices.Problems.ShouldBe([Strings.BodySlideNoPreset]);
        choices.Preset = choices.Presets.Single();
        Find<TextBlock>("Summary").Text.ShouldBe(Formats.Format(Formats.BodySlideSummary, 1));

        var tabs = Find<TabControl>("Tabs");
        tabs.SelectedIndex = 1;
        await Ui.Until(() => Shown<CheckBox>("Outfits"), "the outfits").ConfigureAwait(true);
        Find<TextBox>("Search").Text = "boo";
        choices.Outfits.ShouldHaveSingleItem().InGroup.ShouldBeTrue();
        choices.Selected = choices.Outfits[0];
        await Ui.Until(() => Shown<CheckBox>("Zaps"), "the zaps").ConfigureAwait(true);
        var zap = Find<ItemsControl>("Zaps").GetVisualDescendants().OfType<CheckBox>().Single();
        zap.IsChecked.ShouldBeNull();
        zap.IsChecked = true;
        choices.Choices.Zaps.ShouldHaveSingleItem().Value.ShouldBe(new Dictionary<string, bool> { ["Laces"] = true });
        zap.IsChecked = null;
        choices.Choices.Zaps.ShouldBeEmpty();

        tabs.SelectedIndex = 2;
        await Ui.Until(() => Shown<ComboBox>("Conflicts"), "the conflict").ConfigureAwait(true);
        Find<ListBox>("Conflicts").GetVisualDescendants().OfType<ComboBox>().Single().SelectedIndex = 0;
        await Ui.Until(() => !choices.HasConflicts, "the conflict settled").ConfigureAwait(true);
        Find<TextBlock>("Summary").Text.ShouldBe(Formats.Format(Formats.BodySlideSummary, 2));
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    private static string Script(SkyrimMo2 game)
    {
        var path = game.Tree.File("bodyslide", """
            #!/bin/sh
            root="$BSOS_GAME_DATA_PATH/CalienteTools/BodySlide"
            mkdir -p "$BSOS_OUTPUT_DATA_PATH/meshes"
            for osp in "$root"/SliderSets/*.osp; do
              file=$(sed -n 's:.*<OutputFile[^>]*>\(.*\)</OutputFile>.*:\1:p' "$osp")
              for w in 0 1; do echo built > "$BSOS_OUTPUT_DATA_PATH/meshes/${file}_$w.nif"; done
            done
            echo "All command-line build sets processed successfully!" > "$BSOS_APPDIR/Log_BS.txt"
            """);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        return path;
    }
}
