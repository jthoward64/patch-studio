// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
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
        var path = Path.Combine(Path.GetTempPath(), "patchstudio-filters-" + Guid.NewGuid().ToString("N"), "filters.xml");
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

        using var smithy = new SkyrimMo2();
        smithy.Mod("Smithy").Armors.AddNew("Mail").Name = "Mail";
        using var second = await Listed(smithy, 1, store).ConfigureAwait(true);
        await second.Records!.Saved.Rows.Single().Apply.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => second.Records.Filters.Chips.Single().Missing is not null, "Armory.esp marked missing").ConfigureAwait(true);
        await Ui.Until(() => second.Records.Rows.Count == 0, "nothing passes a value the project lacks").ConfigureAwait(true);
        second.Records.Filters.Chips.Single().Text.ShouldContain("Armory.esp");
        store.All.Single().Chips.Single().Values.ShouldBe([new SavedValue("Armory.esp", "Armory.esp")]);
    });

    private static async Task<ProjectViewModel> Listed(SkyrimMo2 game, int armors, SavedFilters store)
    {
        var project = ProjectSetup.Open(game.Write(), filters: store);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == armors, "the armors listed").ConfigureAwait(true);
        return project;
    }
}
