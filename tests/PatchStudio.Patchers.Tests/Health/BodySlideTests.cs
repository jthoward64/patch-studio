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

public sealed class BodySlideTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Skyrim.esm");

    private static readonly BodySlideBuilds Built = new(
        ["BodySlide Output"],
        [new("meshes/boots", ["Boots"]), new("meshes/gone", ["Gone", "Gone Too"])],
        [new("meshes/cape", ["Cape"])],
        [new("meshes/gone", ["Gone"])],
        ["meshes/old.nif"]);

    [Fact]
    public void MeshesNoModGivesAreAWarningOfferingABodySlideLayerAndWhatBodySlideLeavesAsideIsInformation()
    {
        var result = Run(Built, null);

        result.Text.ShouldBe("Some BodySlide outfits have no built mesh, so they are invisible in game.");
        result.Findings.Select(f => (f.Level, f.Code, ((PatcherText)f.Problem).Text)).ShouldBe(
        [
            (HealthLevel.Warning, "MeshMissing", "2 BodySlide outfits have no built mesh in any mod, so they are invisible in game: Boots, Gone."),
            (HealthLevel.Info, "MeshShipped", "1 BodySlide outfits use the mesh that came with their mod, which is not built to your body: Cape."),
            (HealthLevel.Info, "NoSource", "1 BodySlide outfits are missing their source mesh, so BodySlide cannot build them: Gone."),
            (HealthLevel.Info, "Leftovers", "1 meshes in BodySlide Output are not built by any BodySlide outfit: meshes/old.nif."),
        ]);
        result.Findings.Take(2).Select(f => f.Action).ShouldBe([new AddToolLayer(ToolKind.BodySlide), new AddToolLayer(ToolKind.BodySlide)]);
        result.Findings[3].Subjects.ShouldBe([new ModSubject("BodySlide Output"), new FileSubject("meshes/old.nif")]);
    }

    [Fact]
    public void WithABodySlideLayerNothingIsOfferedAndWithNothingMissingItIsOkBesideItsInformation()
    {
        Run(Built, [new ProjectLayer("b", "BodySlide", "esp", true, GeneratorKind.Tool, ToolKind.BodySlide)]).Findings.ShouldAllBe(f => f.Action == null);

        var info = Run(Built with { Missing = [] }, null);
        (info.Level, info.Text).ShouldBe((HealthLevel.Info, "Every mesh a BodySlide outfit builds is in the modlist."));
        Run(new BodySlideBuilds([], [], [], [], []), null).Text.ShouldBe("The modlist has no BodySlide outfits.");
        Run(null, null).Text.ShouldBe("The modlist has no BodySlide outfits.");
    }

    private static HealthResult Run(BodySlideBuilds? built, IReadOnlyList<ProjectLayer>? layers)
    {
        var modlist = new Building(built);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "bodyslide");
        (check.Live, check.Info.Thorough).ShouldBe((true, false));
        return check.RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject(layers)));
    }

    private sealed class Building(BodySlideBuilds? built)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(Base, Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override BodySlideBuilds? BodySlideBuilds() => built;
    }

}
