// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>The record list's All Types: every type's records in one list, each row saying its type.</summary>
public sealed class AllTypesTests
{
    [Fact]
    public Task AllTypesListsEachRecordAsItsTypeShowsNoTraitsForSeveralTypesAndRunsARecipeOnThemAll() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var tag = armory.Keywords.AddNew("Tag");
        var cuirass = armory.Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        var sword = armory.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        var patcher = new FakePatcher(
            "p", [new FakeKeywordTrait("tag", tag.FormKey)],
            [new FakeRecipe("guess", _ => ["p:tag"], new HashSet<string> { "p:tag" }, runOnly: true, type: new RecipeType("p:guess", "Guesses"))]);
        using var project = ProjectSetup.Open(game.Write(), kind: RecordKinds.AllName, patchers: [patcher]);
        await Ui.Until(
            () => project.Records!.Rows.Any(r => r.Record.FormKey == cuirass.FormKey) && project.Records.Rows.Any(r => r.Record.FormKey == sword.FormKey),
            "the armor and the weapon listed").ConfigureAwait(true);
        var records = project.Records!;
        records.Kinds[0].ShouldBe(records.Kind);
        (records.Kind!.Label, records.ShowsKinds, records.ShowsSlots).ShouldBe((Strings.RecordTypesAll, true, false));
        var armor = records.Rows.Single(r => r.Record.FormKey == cuirass.FormKey);
        var weapon = records.Rows.Single(r => r.Record.FormKey == sword.FormKey);
        (armor.KindLabel, weapon.KindLabel, records.Rows.Single(r => r.Record.FormKey == tag.FormKey).KindLabel).ShouldBe(("Armor", "Weapon", "Keyword"));

        ProjectSetup.Select(project, armor, weapon);
        var traits = project.SelectionTraits!.Traits;
        await Ui.Until(() => traits.SeveralTypes && traits.EmptyText == Strings.TraitsSeveralTypes, "no Traits for several types").ConfigureAwait(true);
        ProjectSetup.Select(project, armor);
        await Ui.Until(() => !traits.SeveralTypes && traits.Layouts.Count > 0, "the armor's Traits").ConfigureAwait(true);

        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "p:guess");
            context.Input.Selected.Applies.ShouldBe(Formats.Format(Formats.RunRecipesApplies, 2, 2));
            context.SetOutput(true);
        });
        await project.RunRecipesFor.Execute([armor, weapon]).ToTask().ConfigureAwait(true);

        await Ui.Until(
            () => project.Session!.Replay.Traits.ContainsKey(cuirass.FormKey) && project.Session.Replay.Traits.ContainsKey(sword.FormKey), "both tagged",
            () => string.Join("; ", project.Problems.Select(p => p.Text))).ConfigureAwait(true);
        project.Session!.Replay.Traits[sword.FormKey].Keys.ShouldBe(["p:tag"]);
    });
}
