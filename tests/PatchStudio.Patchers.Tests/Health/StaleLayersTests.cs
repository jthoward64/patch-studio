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
        var view = new View([stale, off, fresh, hand], new Dictionary<string, Staleness>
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
        Check(new View([fresh, hand], new Dictionary<string, Staleness>())).Text.ShouldBe("Every layer a generator or tool made is up to date.");
    }

    private static HealthResult Check(IProjectView project)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE));
        return BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "stale").Run(new HealthAsk(modlist, new FakeMachine(), project));
    }

    private sealed class View(IReadOnlyList<ProjectLayer> layers, IReadOnlyDictionary<string, Staleness> staleness) : IProjectView
    {
        public IReadOnlyList<ProjectLayer> Layers => layers;

        public IReadOnlyList<ProjectProblem> Problems => [];

        public Staleness StalenessOf(string layer) => staleness.GetValueOrDefault(layer, Staleness.Fresh);
    }
}
