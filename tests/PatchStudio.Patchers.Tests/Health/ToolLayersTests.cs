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

public sealed class ToolLayersTests
{
    private static readonly ProjectLayer Bodies = Tool("b", "Bodies", ToolKind.BodySlide);
    private static readonly ProjectLayer Meshes = Tool("p", "Meshes", ToolKind.PgPatcher);
    private static readonly ProjectLayer Grass = Tool("g", "Grass", ToolKind.GrassCache);

    [Fact]
    public void PgPatcherBelowBodySlideIsAWarningMovingItAboveAndNothingWhenAboveOrOff()
    {
        Codes(false, Meshes, Bodies).ShouldBe([("PgPatcherBelowBodySlide", "The PGPatcher layer Meshes is below the BodySlide layer Bodies, so it does not patch the meshes BodySlide builds; move it above.",
            new MoveLayer("p", "b", true))]);
        Codes(false, Bodies, Meshes).ShouldBeEmpty();
        Codes(false, Meshes, Bodies with { Enabled = false }).ShouldBeEmpty();
    }

    [Fact]
    public void DynDolodsGrassIsJudgedAgainstTheGrassCachesItReads()
    {
        var unknown = Tool("d", "Detail", ToolKind.DynDolod);
        ProjectLayer Lod(string grass) => unknown with { Lod = new LodSettings { Options = new Dictionary<string, string> { ["DoGrass"] = grass } } };

        Codes(false, Lod("1"), Grass).ShouldBe([("GrassCacheAbove", "The grass cache layer Grass is above the DynDOLOD layer Detail, so DynDOLOD does not read it for grass LOD; move it below.",
            new MoveLayer("g", "d", false))]);
        Codes(true, unknown, Grass).Select(c => c.Code).ShouldBe(["GrassCacheAbove"]);
        Codes(false, Lod("0"), Grass).ShouldBeEmpty();

        Codes(false, Grass, Lod("0")).ShouldBe([("LodGrassOff", "The DynDOLOD layer Detail has grass off, so it makes no grass LOD from the grass cache below it.",
            new OpenLayerSettings("d", "DoGrass"))]);
        Codes(true, Lod("0")).Select(c => c.Code).ShouldBe(["LodGrassOff"]);
        Codes(false, Lod("0")).ShouldBeEmpty();

        Codes(false, Lod("1")).ShouldBe([("LodGrassNoCache", "The DynDOLOD layer Detail has grass on, but there is no grass cache in the modlist or the layers below, so it makes no grass LOD.",
            new AddToolLayer(ToolKind.GrassCache))]);
        Codes(true, Lod("1")).ShouldBeEmpty();
        Codes(false, Grass, Lod("1")).ShouldBeEmpty();
        Codes(false, unknown).ShouldBeEmpty();
    }

    [Fact]
    public void WithNoProjectOrNothingWrongItIsOk()
    {
        var modlist = new Cached(false);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "tools");
        foreach (var project in new[] { null, new View([Bodies, Meshes]) })
        {
            var result = check.Run(new HealthAsk(modlist, new FakeMachine(), project));
            (result.Findings.Count, result.Text).ShouldBe((0, "Each tool layer sees what the tools below it make."));
        }
    }

    private static ProjectLayer Tool(string id, string name, ToolKind tool) => new(id, name, "esp", true, GeneratorKind.Tool, tool);

    private static IReadOnlyList<(string Code, string Text, FindingAction? Action)> Codes(bool cached, params ProjectLayer[] layers)
    {
        var modlist = new Cached(cached);
        var result = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "tools").Run(new HealthAsk(modlist, new FakeMachine(), new View(layers)));
        return [.. result.Findings.Select(f => (f.Code, ((PatcherText)f.Problem).Text, f.Action))];
    }

    private sealed class Cached(bool cached)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override IEnumerable<string> FilesUnder(string folder, bool nested = true) =>
            cached && folder == "grass" ? ["grass/Tamriel_0_0.cgid"] : base.FilesUnder(folder, nested);
    }

    private sealed class View(IReadOnlyList<ProjectLayer> layers) : IProjectView
    {
        public IReadOnlyList<ProjectLayer> Layers => layers;

        public IReadOnlyList<ProjectProblem> Problems => [];

        public Staleness StalenessOf(string layer) => Staleness.Fresh;
    }
}
