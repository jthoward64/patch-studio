// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>Record list filters saved by name for every project, applied in place of the chips, a value a project lacks marked and matching nothing.</summary>
public sealed class SavedFilterTests
{
    [Fact]
    public void SavedFiltersAreKeptInTheirFileOneOfANameReplacingTheOneBefore()
    {
        var path = Path.Combine(TestTemp.Path("filters"), "filters.xml");
        var store = SavedFilters.Load(path);
        static SavedFilter Heavy(string key) => new("Heavy", [new SavedChip("keyword", false, [new SavedValue(key, key)])]);

        store.Save(Heavy("ArmorHeavy"));
        store.Save(new SavedFilter("Not mine", [new SavedChip("plugin", true, [new SavedValue("Armory.esp", "Armory.esp"), new SavedValue("Smithy.esp", "Smithy.esp")])]));
        store.Save(Heavy("ArmorLight"));

        SavedFilters.Load(path).All.Select(f => (f.Name, f.Chips.Single().Kind, f.Chips.Single().Negated, string.Join(",", f.Chips.Single().Values.Select(v => v.Key))))
            .ShouldBe([("Heavy", "keyword", false, "ArmorLight"), ("Not mine", "plugin", true, "Armory.esp,Smithy.esp")]);
        store.Delete("Heavy");
        SavedFilters.Load(path).All.Select(f => f.Name).ShouldBe(["Not mine"]);
    }

    [Fact]
    public Task AFilterNeedingAllItsValuesStillDoesOnceReadBackAndApplied() => Headless.Run(async () =>
    {
        var path = Path.Combine(TestTemp.Path("filters"), "filters.xml");
        using var game = new SkyrimMo2("Heavy", "Daedric");
        var armory = game.Mod("Armory");
        void Armor(string name, params string[] keywords)
        {
            var armor = armory.Armors.AddNew(name);
            (armor.Name, armor.Keywords) = (name, [.. keywords.Select(k => game.Keyword(k).ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>())]);
        }
        Armor("Both", "Heavy", "Daedric");
        Armor("Iron", "Heavy");
        using (var project = await Listed(game, 2, SavedFilters.Load(path)).ConfigureAwait(true))
        {
            var records = project.Records!;
            records.Filters.Wanted = true;
            await records.Filters.AddTypedAsync("kw:Heavy", TestContext.Current.CancellationToken).ConfigureAwait(true);
            await records.Filters.AddTypedAsync("kw:Daedric", TestContext.Current.CancellationToken).ConfigureAwait(true);
            records.Filters.Chips.ShouldHaveSingleItem().NeedsAll = true;
            await Ui.Until(() => records.Rows.Count == 1, "the armor with both").ConfigureAwait(true);
            records.Saved.Name = "Daedric plate";
            await records.Saved.Save.Execute().ToTask().ConfigureAwait(true);
        }

        using var again = await Listed(game, 2, SavedFilters.Load(path)).ConfigureAwait(true);
        await again.Records!.Saved.Rows.Single().Apply.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => ProjectSetup.Listed(again).SequenceEqual(["Both"]), "the armor with both again").ConfigureAwait(true);
        again.Records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Has Keyword: Heavy and Daedric");
    });

    [Fact]
    public Task AFilterSavedInOneProjectNarrowsTheListAgainThereAndMarksWhatAnotherLacks() => Headless.Run(async () =>
    {
        var store = TestFilters.New();
        using var armory = new SkyrimMo2();
        armory.Mod("Armory").Armors.AddNew("Plate").Name = "Plate";
        armory.Mod("Smithy").Armors.AddNew("Mail").Name = "Mail";
        using var first = await Listed(armory, 2, store).ConfigureAwait(true);
        var records = first.Records!;
        (await records.Filters.AddTypedAsync("plugin:Armory.esp", TestContext.Current.CancellationToken).ConfigureAwait(true))!.Problem.ShouldBeNull();
        await Ui.Until(() => records.Rows.Count == 1, "only the plate").ConfigureAwait(true);

        records.Saved.Name = "From the armory";
        await records.Saved.Save.Execute().ToTask().ConfigureAwait(true);
        records.Filters.ClearAll.Execute().Subscribe();
        await Ui.Until(() => records.Rows.Count == 2, "both armors again").ConfigureAwait(true);
        await records.Saved.Rows.Single().Apply.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => records.Rows.Count == 1 && records.Filters.Chips.Single().Values.Single().Saved is null, "the plate by its plugin").ConfigureAwait(true);
        records.Rows.Single().Name.ShouldBe("Plate");
        records.Filters.Chips.Single().Missing.ShouldBeNull();
        records.Saved.Name.ShouldBeEmpty();
        records.Saved.Replaces.ShouldBeFalse();
        records.Saved.Name = " From the armory ";
        records.Saved.Replaces.ShouldBeTrue();
        records.Saved.Name = "From the Armory";
        records.Saved.Replaces.ShouldBeFalse();

        using var smithy = new SkyrimMo2();
        smithy.Mod("Smithy").Armors.AddNew("Mail").Name = "Mail";
        using var second = await Listed(smithy, 1, store).ConfigureAwait(true);
        await second.Records!.Saved.Rows.Single().Apply.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => second.Records.Filters.Chips.Single().Missing is not null, "Armory.esp marked missing").ConfigureAwait(true);
        await Ui.Until(() => second.Records.Rows.Count == 0, "nothing passes a value the project lacks").ConfigureAwait(true);
        second.Records.Filters.Chips.Single().Text.ShouldContain("Armory.esp");
        store.All.Single().Chips.Single().Values.ShouldBe([new SavedValue("Armory.esp", "Armory.esp")]);
    });

    [Fact]
    public Task AFilterKeepsShowingRecordsSharingTheseMeshesAndHowTheyAreGrouped() => Headless.Run(async () =>
    {
        var path = Path.Combine(TestTemp.Path("filters"), "filters.xml");
        var store = SavedFilters.Load(path);
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var addon = armory.ArmorAddons.AddNew("PlateAA");
        addon.WorldModel = new Mutagen.Bethesda.Plugins.Records.GenderedItem<Mutagen.Bethesda.Skyrim.Model?>(new Mutagen.Bethesda.Skyrim.Model { File = "armor/plate.nif" }, null);
        var cuirass = armory.Armors.AddNew("PlateCuirass");
        cuirass.Name = "Plate Cuirass";
        cuirass.Armature.Add(addon);
        armory.Armors.AddNew("IronHelmet").Name = "Iron Helmet";
        var tough = game.Mod("Stats").Armors.AddNew("ToughCuirass");
        tough.Name = "A Tough Cuirass";
        tough.Armature.Add(addon);
        using var project = await Listed(game, 3, store).ConfigureAwait(true);
        var records = project.Records!;
        ProjectSetup.Select(project, records.Rows.Single(r => r.Name == "Plate Cuirass"));
        records.NarrowToSameMeshes();
        await Ui.Until(() => records.Rows.Count == 2, "the two cuirasses").ConfigureAwait(true);
        (records.StackSameMeshes, records.MatchTextures) = (true, true);
        await Ui.Until(() => records.Rows.Count == 1, "the cuirasses as one row").ConfigureAwait(true);

        records.Saved.Name = "Plate set";
        await records.Saved.Save.Execute().ToTask().ConfigureAwait(true);
        records.Filters.ClearAll.Execute().Subscribe();
        (records.StackSameMeshes, records.MatchTextures) = (false, false);
        await Ui.Until(() => records.Rows.Count == 3, "every armor again").ConfigureAwait(true);
        await records.Saved.Rows.Single().Apply.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => records.Rows.Count == 1, "the cuirasses as one row again").ConfigureAwait(true);
        (records.StackSameMeshes, records.MatchTextures).ShouldBe((true, true));
        var chip = records.Filters.Chips.ShouldHaveSingleItem();
        chip.Kind.ShouldBe(FilterKinds.SameMeshes);
        (chip.Missing, chip.Values.Single().Saved).ShouldBe((null, null));
        var reloaded = SavedFilters.Load(path).All.Single();
        (reloaded.Name, reloaded.Group, reloaded.Textures).ShouldBe(("Plate set", true, true));
        reloaded.Chips.Select(c => (c.Kind, c.Negated, Values: string.Join(";", c.Values))).ShouldBe(store.All.Single().Chips.Select(c => (c.Kind, c.Negated, Values: string.Join(";", c.Values))));
    });

    [Fact]
    public Task AFilterKeepsShowingTheSetOfTheseArmorsAndWhatItLacks() => Headless.Run(async () =>
    {
        var path = Path.Combine(TestTemp.Path("filters"), "filters.xml");
        var store = SavedFilters.Load(path);
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("ArmorElvenCuirass").Name = "Elven Armor";
        armory.Armors.AddNew("ArmorElvenHelmet").Name = "Elven Helmet";
        armory.Armors.AddNew("ArmorGlassCuirass").Name = "Glass Armor";
        using var project = await Listed(game, 3, store).ConfigureAwait(true);
        var records = project.Records!;
        ProjectSetup.Select(project, records.Rows.Single(r => r.Name == "Elven Helmet"));
        await records.NarrowToSameSetAsync().ConfigureAwait(true);
        await Ui.Until(() => records.Rows.Count == 2, "the elven set").ConfigureAwait(true);
        var tip = records.Filters.Chips.Single().Tip;
        tip.ShouldNotBeNull();

        records.Saved.Name = "Elven set";
        await records.Saved.Save.Execute().ToTask().ConfigureAwait(true);
        records.Filters.ClearAll.Execute().Subscribe();
        await Ui.Until(() => records.Rows.Count == 3, "every armor again").ConfigureAwait(true);
        await records.Saved.Rows.Single().Apply.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => records.Rows.Count == 2 && records.Filters.Chips.Single().Values.Single().Saved is null, "the elven set again").ConfigureAwait(true);
        var chip = records.Filters.Chips.Single();
        (chip.Kind, chip.Missing, chip.Tip).ShouldBe((FilterKinds.SameSet, null, tip));
        records.Rows.Select(r => r.Name).ShouldBe(["Elven Armor", "Elven Helmet"], ignoreOrder: true);
    });

    [Fact]
    public Task ShowingTheSavedFiltersInTheFlyoutReadsEveryKindTheyCanName() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plate").Name = "Plate";
        using var project = await Listed(game, 1, TestFilters.New()).ConfigureAwait(true);
        var records = project.Records!;
        records.FiltersOpen = true;
        var flyout = records.Filters.Flyout;
        (records.Filters.CostlyOpen, flyout.SavedShown).ShouldBe((false, false));

        flyout.Selected = flyout.Entries[^1];
        (flyout.Selected.Title, flyout.SavedShown, records.Filters.CostlyOpen).ShouldBe((Strings.SavedFilters, true, true));
        await Ui.Until(() => records.Filters.Reads.Kinds.ContainsKey(FilterKinds.Keyword), "the keywords read").ConfigureAwait(true);
        records.FiltersOpen = false;
        records.Filters.CostlyOpen.ShouldBeFalse();
    });

    private static async Task<ProjectViewModel> Listed(SkyrimMo2 game, int armors, SavedFilters store)
    {
        var project = ProjectSetup.Open(game.Write(), filters: store);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == armors, "the armors listed").ConfigureAwait(true);
        return project;
    }
}
