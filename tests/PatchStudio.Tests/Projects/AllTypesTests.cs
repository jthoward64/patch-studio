// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects.Filters;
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

    [Fact]
    public Task AllTypesOffersTheFiltersAnyOfItsTypesTakesAndTheyNarrowRecordsOfEveryType() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var race = game.Master.Races.AddNew("Wearer");
        race.Flags = Race.Flag.Playable;
        var armory = game.Mod("Armory");
        var addon = armory.ArmorAddons.AddNew("CuirassAA");
        addon.Race.SetTo(race);
        var cuirass = armory.Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        cuirass.Armature.Add(addon);
        armory.Armors.AddNew("Unnamed");
        var sword = armory.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        using var project = ProjectSetup.Open(game.Write(), kind: RecordKinds.AllName);
        await Ui.Until(() => project.Records!.Rows.Any(r => r.Record.FormKey == sword.FormKey), "the weapon listed").ConfigureAwait(true);
        var records = project.Records!;

        var named = await Chips.Add(records, FilterKinds.Named, "").ConfigureAwait(true);
        await Ui.Until(
            () => records.Rows.All(r => r.Name.Length > 0) && Listed(records).Contains(cuirass.FormKey) && Listed(records).Contains(sword.FormKey), "only named records, the armor and weapon among them")
            .ConfigureAwait(true);
        records.Filters.Remove(named);
        var raced = records.Filters.Offers.Where(o => o.Kind == FilterKinds.Race).ShouldHaveSingleItem();
        records.Filters.Add(raced);

        await Ui.Until(() => Listed(records).SetEquals([cuirass.FormKey, addon.FormKey]), "the armor and its addon only", () => string.Join(", ", Listed(records))).ConfigureAwait(true);
    });

    private static HashSet<Mutagen.Bethesda.Plugins.FormKey> Listed(ViewModels.Projects.RecordListViewModel records) => [.. records.Rows.Select(r => r.Record.FormKey)];
}
