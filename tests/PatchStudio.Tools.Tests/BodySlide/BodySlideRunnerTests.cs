// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.BodySlide;

/// <summary>BodySlide layers from the Layers panel: outfits chosen, conflicts settled, built into a mod of the project's, and told when out of date.</summary>
public sealed class BodySlideRunnerTests
{
    [Fact]
    public Task OutfitsAreChosenBuiltIntoAModAndTheirLayerTellsWhatIsMissing() => Headless.Run(async () =>
    {
        using var game = BodySlideGame.Make();
        // someone else's mod of the project's name
        game.Files("Test", "readme.txt", "theirs");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "assets/skyrimse/outfits/guard/cuirassf_1.nif"), game.Tree.Path("MO2/mods/Earlier/CalienteTools/BodySlide/ShapeData/S/s.nif"), overwrite: true);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        project.BodySlideCache = game.Tree.Path("cache");
        var (asked, allowed) = (new List<Confirmation>(), false);
        using var making = project.BuiltMod.NewMod.RegisterHandler(context =>
        {
            asked.Add(context.Input);
            context.SetOutput(allowed);
        });
        LayerRow? Row() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsBodySlide);

        await project.Layers.AddBodySlide.Execute().ToTask().ConfigureAwait(true);
        var editor = project.Workspaces!.Current.Editor.ShouldBeOfType<LayerOutfitsViewModel>();
        await Ui.Until(() => editor.CanChange, "the outfits read").ConfigureAwait(true);
        editor.Groups.Single(g => g.Name == "All").IsChosen = true;
        editor.Preset = editor.Presets.Single(p => p.Label == "Slim");

        await Ui.Until(() => Row()?.Build?.Tag == Strings.LayerNotBuilt, "the layer not built", () => Row()?.Build?.ToString() ?? "no row").ConfigureAwait(true);
        Row()!.Retypes.ShouldBeFalse();
        Row()!.Build!.Reasons!.ShouldContain(Formats.Format(Formats.BodySlideTied, "meshes/dress", 2));
        await project.Layers.BuildOutfits.Execute().ToTask().ConfigureAwait(true);
        project.Session!.BuiltFolder.ShouldBeNull();

        allowed = true;
        await project.Layers.BuildOutfits.Execute().ToTask().ConfigureAwait(true);

        var mod = game.Tree.Path("MO2/mods/Test 2");
        asked.Count.ShouldBe(2);
        File.Exists(Path.Combine(mod, "meshes/boots_0.nif")).ShouldBeTrue(string.Join("; ", project.Problems));
        await Ui.Until(() => Row()?.Build?.Tag == Strings.BodySlideIncomplete, "the conflict left", () => Row()?.Build?.ToString() ?? "").ConfigureAwait(true);
        await editor.SettleTies.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !editor.HasConflicts, "the conflict settled").ConfigureAwait(true);
        ((OutfitChoices)project.Session!.Project.Layers.Single(l => l.Settings is OutfitChoices).Settings!).Outfits.ShouldBe([new OutfitId("later.osp", "Dress")]);
        await Ui.Until(() => Row()?.Build?.Tag == Strings.BodySlideOutOfDate, "the layer out of date", () => Row()?.Build?.ToString() ?? "").ConfigureAwait(true);

        await project.Layers.BuildOutfits.Execute().ToTask().ConfigureAwait(true);

        asked.Count.ShouldBe(2);
        await Ui.Until(() => Row()?.Build is { Tag: null }, "the layer built", () => Row()?.Build?.ToString() ?? "").ConfigureAwait(true);
        Row()!.Below.ShouldBe(Formats.Format(Formats.BodySlideDetail, 2, 2));
        ExportedMods.ProjectOf(mod).ShouldBe(project.Session!.Project.Id);
        Directory.GetFiles(game.Tree.Path("MO2/mods/Test")).ShouldHaveSingleItem();
    });
}
