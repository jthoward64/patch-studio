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
    public Task PickingAWeightClassInItsSelectSwapsItAndUndoSwapsItBack() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Shows(project, "Light").ConfigureAwait(true);

        var weight = TraitTree.Select(project.Traits!, "Heavy")!;
        weight.Selected = weight.Options.Single(o => o.Label == "Heavy");
        // the select shows a pick at once; the change it starts finishes later
        await Ui.Until(() => project.IsDirty, "the pick to change the project").ConfigureAwait(true);
        await Shows(project, "Heavy").ConfigureAwait(true);

        project.Project.Actions.ShouldHaveSingleItem().ShouldBeOfType<ApplyTrait>().Trait.ShouldBe("vanilla:ArmorHeavy");
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.IsDirty, "the change to be undone").ConfigureAwait(true);
        await Shows(project, "Light").ConfigureAwait(true);
        project.Project.Actions.ShouldBeEmpty();
    });

    private static Task Shows(ViewModels.Projects.ProjectViewModel project, string weight) =>
        Ui.Until(
            () => TraitTree.Select(project.Traits!, weight)?.Selected?.Label == weight,
            $"the weight class select to show {weight}",
            () => $"it shows {TraitTree.Select(project.Traits!, weight)?.Selected?.Label ?? "nothing"}");
}
