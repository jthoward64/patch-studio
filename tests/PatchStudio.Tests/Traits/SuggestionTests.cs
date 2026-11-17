// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class SuggestionTests
{
    [Fact]
    public Task AcceptingDismissingAndAcceptingTheRestEachRecordTheirActionAndLeaveTheList() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorCuirass", "ArmorMaterialIronBanded", "VendorItemArmor");
        var cuirass = game.Mod("Armory").Armors.AddNew("BandedCuirass");
        cuirass.Name = "Iron Banded Cuirass";
        cuirass.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => Suggested(project).Order().SequenceEqual(["Armor", "Armor Cuirass", "Heavy", "Iron Banded"]), "vanilla's suggestions", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);

        await Row(project, "Armor Cuirass").Accept.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Suggested(project).Contains("Armor Cuirass"), "the accepted suggestion to leave").ConfigureAwait(true);
        await Row(project, "Armor").Dismiss.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Suggested(project).Contains("Armor"), "the dismissed suggestion to leave").ConfigureAwait(true);
        await project.Traits!.Suggestions.Single().AcceptAll.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Suggested(project).Count == 0, "the rest to be accepted").ConfigureAwait(true);

        project.Project.Actions.ShouldBe(
        [
            new ApplyTrait("vanilla:ArmorCuirass", [cuirass.FormKey], "vanilla:suggest"),
            new DismissSuggestion("vanilla:suggest", "vanilla:VendorItemArmor", [cuirass.FormKey]),
            new ApplyTrait("vanilla:ArmorHeavy", [cuirass.FormKey], "vanilla:suggest"),
            new ApplyTrait("vanilla:ArmorMaterialIronBanded", [cuirass.FormKey], "vanilla:suggest"),
        ], Actions.Comparer);
        project.Session!.Replay.Traits[cuirass.FormKey].Keys.Order().ShouldBe(["vanilla:ArmorCuirass", "vanilla:ArmorHeavy", "vanilla:ArmorMaterialIronBanded"]);
    });

    private static List<string> Suggested(ProjectViewModel project) => [.. project.Traits!.Suggestions.SelectMany(g => g.Rows).Select(r => r.DisplayName)];

    private static ViewModels.Traits.SuggestionRowViewModel Row(ProjectViewModel project, string name) =>
        project.Traits!.Suggestions.SelectMany(g => g.Rows).Single(r => r.DisplayName == name);
}
