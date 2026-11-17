// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class TraitLayoutTests
{
    [Fact]
    public Task TickingAWeightClassInItsCategorySwapsItAndUndoSwapsItBack() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Shows(project, "Light").ConfigureAwait(true);

        await TraitTree.Row(project.Traits!, "Heavy")!.Toggle.Execute().ToTask().ConfigureAwait(true);
        await Shows(project, "Heavy").ConfigureAwait(true);

        project.Project.Actions.ShouldHaveSingleItem().ShouldBeOfType<ApplyTrait>().Trait.ShouldBe("vanilla:ArmorHeavy");
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Shows(project, "Light").ConfigureAwait(true);
        project.Project.Actions.ShouldBeEmpty();
    });

    // the one weight class ticked in the layout, the other not
    private static Task Shows(ViewModels.Projects.ProjectViewModel project, string ticked) =>
        Ui.Until(
            () => TraitTree.Row(project.Traits!, ticked)?.IsChecked == true && TraitTree.Row(project.Traits!, ticked == "Heavy" ? "Light" : "Heavy")?.IsChecked == false,
            $"only {ticked} to show ticked",
            () => $"Heavy {TraitTree.Row(project.Traits!, "Heavy")?.IsChecked}, Light {TraitTree.Row(project.Traits!, "Light")?.IsChecked}");
}
