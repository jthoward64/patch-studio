// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class CostlyFilterTests
{
    [Fact]
    public Task OpeningFiltersOffersTheCheapKindsAtOnceAndReadsKeywordsOnlyOnceTheirSectionOpens() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2(["Mark01"]);
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        cuirass.Keywords = [game.Keyword("Mark01").ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>()];
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 1, "the armor").ConfigureAwait(true);

        records.FiltersOpen = true;
        await Ui.Until(() => records.Filters.Sections.Any(s => s.Kind == FilterKinds.Plugin && s.HasValues), "the plugins offered").ConfigureAwait(true);
        var keywords = records.Filters.Sections.Single(s => s.Kind == FilterKinds.Keyword);
        (keywords.Pending, keywords.HasValues, keywords.Values.Count).ShouldBe((true, true, 0));
        records.Filters.Reads.Kinds.ContainsKey(FilterKinds.Keyword).ShouldBeFalse();

        keywords.IsExpanded = true;
        await Ui.Until(() => !keywords.Pending && keywords.Values.Count == 1, "the keywords read").ConfigureAwait(true);
        keywords.Values.Single().Label.ShouldBe("Mark01");
        records.Filters.Sections.Single(s => s.Kind == FilterKinds.Keyword).ShouldBeSameAs(keywords);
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
        await Ui.Until(() => records.Filters.Sections.Any(s => s.Kind == FilterKinds.Keyword), "the keyword section").ConfigureAwait(true);
        records.FiltersOpen = false;
        Volatile.Write(ref holding, true);
        records.Filters.Sections.Single(s => s.Kind == FilterKinds.Keyword).IsExpanded = true;

        records.FiltersOpen = true;
        await Ui.Until(() => records.Filters.Sections.Any(s => s.Kind == FilterKinds.Plugin && s.HasValues), "the plugins while the keywords are read").ConfigureAwait(true);
        records.Filters.Sections.Single(s => s.Kind == FilterKinds.Keyword).Pending.ShouldBeTrue();
        held.Set();
        await Ui.Until(() => records.Filters.Sections.Single(s => s.Kind == FilterKinds.Keyword) is { Pending: false, Values.Count: 1 }, "the keywords read").ConfigureAwait(true);
    });
}
