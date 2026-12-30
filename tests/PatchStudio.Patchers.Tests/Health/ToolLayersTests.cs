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
        Codes(false, Meshes, Bodies).ShouldBe([("PgPatcherBelowBodySlide", "The PGPatcher layer Meshes is below the BodySlide layer Bodies, so it does not patch the meshes BodySlide builds. Move it above the BodySlide layer.",
            new MoveLayer("p", "b", true))]);
        Codes(false, Bodies, Meshes).ShouldBeEmpty();
        Codes(false, Meshes, Bodies with { Enabled = false }).ShouldBeEmpty();
    }

    [Fact]
    public void DynDolodsGrassIsJudgedAgainstTheGrassCachesItReads()
    {
        var unknown = Tool("d", "Detail", ToolKind.DynDolod);
        ProjectLayer Lod(string grass) => unknown with { Lod = new LodSettings { Options = new Dictionary<string, string> { ["DoGrass"] = grass } } };

        Codes(false, Lod("1"), Grass).ShouldBe([("GrassCacheAbove", "The grass cache layer Grass is above the DynDOLOD layer Detail, so DynDOLOD does not use it for grass LOD. Move it below the DynDOLOD layer.",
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
    public void LodliteNeedsItsPluginAndNoOtherLod()
    {
        var (lodlite, detail, terrain) = (Tool("l", "Far", ToolKind.Lodlite), Tool("d", "Detail", ToolKind.DynDolod), Tool("x", "Ground", ToolKind.XLodGen));

        Codes(false, lodlite, detail, terrain).Select(c => c.Code).ShouldBe(["LodTwice", "LodTwice", "LodliteNoPlugin"]);
        Codes(false, lodlite)[0].Text.ShouldBe("The layer Far is made by lodlite, but lodlite's SKSE plugin is not in the modlist, so the game shows only part of its LOD. Install the plugin.");
        Codes(false, lodlite with { Enabled = false }, detail).ShouldBeEmpty();
        CodesOf(new Cached(false) { Extending = ["Lodlite.dll"] }, lodlite, Grass).ShouldBeEmpty();
        CodesOf(new Cached(false) { Extending = ["lodlite.dll"] }, detail, lodlite)[0].Text.ShouldBe("The layers Far and Detail both make LOD for the same worlds, so the files of one overwrite the other's. Turn one of them off.");
    }

    [Fact]
    public void WithNoToolLayersOrNothingWrongItIsOk()
    {
        var modlist = new Cached(false);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "tools");
        foreach (var project in new[] { new FakeProject(), new FakeProject([Bodies, Meshes]) })
        {
            var result = check.RunNamed(new HealthAsk(modlist, new FakeMachine(), project));
            (result.Findings.Count, result.Text).ShouldBe((0, "No tool layer leaves out what another tool makes."));
        }
    }

    private static ProjectLayer Tool(string id, string name, ToolKind tool) => new(id, name, "esp", true, GeneratorKind.Tool, tool);

    private static IReadOnlyList<(string Code, string Text, FindingAction? Action)> Codes(bool cached, params ProjectLayer[] layers) => CodesOf(new Cached(cached), layers);

    private static IReadOnlyList<(string Code, string Text, FindingAction? Action)> CodesOf(Cached modlist, params ProjectLayer[] layers)
    {
        var result = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "tools").RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject(layers)));
        return [.. result.Findings.Select(f => (f.Code, ((PatcherText)f.Problem).Text, f.Action))];
    }

    private sealed class Cached(bool cached)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public IReadOnlyList<string> Extending { get; init; } = [];

        public override IReadOnlyList<ExtenderPlugin> ExtenderPlugins => [.. Extending.Select(p => new ExtenderPlugin(p, System.Reflection.PortableExecutable.Machine.Amd64, default, false, null))];

        public override IEnumerable<string> FilesUnder(string folder, bool nested = true) =>
            cached && folder == "grass" ? ["grass/Tamriel_0_0.cgid"] : base.FilesUnder(folder, nested);
    }

}
