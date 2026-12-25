// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class CostlyFilterTests
{
    [Fact]
    public Task OpeningFiltersOffersTheCheapKindsAtOnceAndReadsKeywordsOnlyOnceTheyAreChosen() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2(["Mark01"]);
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        cuirass.Keywords = [game.Keyword("Mark01").ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>()];
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 1, "the armor").ConfigureAwait(true);

        records.FiltersOpen = true;
        await Ui.Until(() => records.Filters.Flyout.Sections.Any(s => s.Kind == FilterKinds.Plugin && s.HasValues), "the plugins offered").ConfigureAwait(true);
        var keywords = Chips.Section(records.Filters, FilterKinds.Keyword);
        (keywords.Pending, keywords.HasValues, keywords.Values.Count).ShouldBe((true, true, 0));
        records.Filters.Reads.Kinds.ContainsKey(FilterKinds.Keyword).ShouldBeFalse();

        Chips.Choose(records.Filters, FilterKinds.Keyword);
        records.Filters.Flyout.Rows.ShouldBe([keywords]);
        await Ui.Until(() => !keywords.Pending && keywords.Values.Count == 1, "the keywords read").ConfigureAwait(true);
        keywords.Values.Single().Label.ShouldBe("Mark01");
        Chips.Section(records.Filters, FilterKinds.Keyword).ShouldBeSameAs(keywords);
        records.Filters.Flyout.Rows.ShouldBe([keywords, keywords.Values.Single()]);

        // once read they stay so while the flyout is open, so coming back to them waits for nothing
        Chips.Choose(records.Filters, FilterKinds.Plugin);
        records.Filters.CostlyOpen.ShouldBeTrue();
        Chips.Choose(records.Filters, FilterKinds.Keyword).Values.Single().Label.ShouldBe("Mark01");
        records.FiltersOpen = false;
        records.Filters.CostlyOpen.ShouldBeFalse();

        // a search asks for every kind
        Chips.Choose(records.Filters, FilterKinds.Plugin);
        records.FiltersOpen = true;
        records.Filters.CostlyOpen.ShouldBeFalse();
        records.Filters.Flyout.Search = "mark";
        records.Filters.CostlyOpen.ShouldBeTrue();
        await Ui.Until(() => records.Filters.Flyout.Rows.OfType<FacetValue>().Any(v => v.Label == "Mark01"), "the keyword found").ConfigureAwait(true);
        records.FiltersOpen = false;
        records.Filters.CostlyOpen.ShouldBeFalse();
    });

    [Fact]
    public Task TheCheapKindsShowWhileTheCostlyOnesAreStillRead() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2(["Mark01"]);
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        cuirass.Keywords = [game.Keyword("Mark01").ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>()];
        using var held = new ManualResetEventSlim();
        var holding = false;
        var patcher = new FakePatcher("p", [new FakeTrait("slow", _ => [], applies: _ => !Volatile.Read(ref holding) || held.Wait(TimeSpan.FromSeconds(20)))]);
        using var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 1, "the armor").ConfigureAwait(true);
        records.FiltersOpen = true;
        await Ui.Until(() => records.Filters.Flyout.Sections.Any(s => s.Kind == FilterKinds.Keyword), "the keyword section").ConfigureAwait(true);
        records.FiltersOpen = false;
        Volatile.Write(ref holding, true);
        Chips.Choose(records.Filters, FilterKinds.Keyword);

        records.FiltersOpen = true;
        await Ui.Until(() => records.Filters.Flyout.Sections.Any(s => s.Kind == FilterKinds.Plugin && s.HasValues), "the plugins while the keywords are read").ConfigureAwait(true);
        Chips.Section(records.Filters, FilterKinds.Keyword).Pending.ShouldBeTrue();
        held.Set();
        await Ui.Until(() => Chips.Section(records.Filters, FilterKinds.Keyword) is { Pending: false, Values.Count: 1 }, "the keywords read").ConfigureAwait(true);
    });
}
