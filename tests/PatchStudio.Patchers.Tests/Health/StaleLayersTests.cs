// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using Shouldly;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class StaleLayersTests
{
    [Fact]
    public void OnlyEnabledGeneratedLayersThatAreStaleAreWarningsEachRebuiltByItsAction()
    {
        ProjectLayer stale = new("s", "Armor Keywords", "esp", true, GeneratorKind.Recipes);
        ProjectLayer off = new("o", "Old Run", "esp", false, GeneratorKind.Recipes);
        ProjectLayer fresh = new("f", "Fresh Run", "esp", true, GeneratorKind.Recipes);
        ProjectLayer hand = new("h", "By Hand", "esp", true);
        var view = new FakeProject([stale, off, fresh, hand], new Dictionary<string, Staleness>
        {
            ["s"] = new([StaleReason.LoadOrder, StaleReason.Settings]),
            ["o"] = new([StaleReason.Records]),
        });

        var result = Check(view);

        var finding = result.Findings.ShouldHaveSingleItem();
        (finding.Level, finding.Code, finding.Subjects.ShouldHaveSingleItem(), finding.Action).ShouldBe(
            (HealthLevel.Warning, "LayerStale", new LayerSubject("s"), new RerunLayer("s")));
        ((PatcherText)finding.Problem).Text.ShouldBe("Armor Keywords is out of date: the load order changed, its settings changed.");
        result.Text.ShouldBe("Some layers are out of date: building them again brings them up to date.");
        Check(new FakeProject([fresh, hand], new Dictionary<string, Staleness>())).Text.ShouldBe("Every layer a generator or tool made is up to date.");
    }

    [Fact]
    public void AToolLayerItsProgramWouldBuildAgainIsAWarningInTheProgramsWordsBesideOneForWhatChangedSinceItRan()
    {
        ProjectLayer bodies = new("b", "BodySlide", "esp", true, GeneratorKind.Tool, ToolKind.BodySlide);
        var view = new FakeProject([bodies], new Dictionary<string, Staleness>
        {
            ["b"] = new([StaleReason.Files]) { Build = ["Not built, or changed since: 2 of 5", "Built, but no longer chosen: 1"] },
        });

        var result = Check(view);

        result.Findings.Select(f => (f.Code, ((PatcherText)f.Problem).Text, f.Action)).ShouldBe([
            ("LayerStale", "BodySlide is out of date: input files changed.", new RerunLayer("b")),
            ("LayerUnbuilt", "BodySlide needs building: Not built, or changed since: 2 of 5; Built, but no longer chosen: 1.", new RerunLayer("b"))]);
        new Staleness([]) { Build = ["x"] }.ShouldSatisfyAllConditions(s => s.Stale.ShouldBeTrue(), s => s.ShouldNotBe(new Staleness([]) { Build = ["y"] }));
    }

    private static HealthResult Check(IProjectView project)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE));
        return BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "stale").RunNamed(new HealthAsk(modlist, new FakeMachine(), project));
    }

}
