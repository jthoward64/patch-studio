// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Tests.Tools;
using PatchStudio.DynDolod;
using PatchStudio.Pandora;
using PatchStudio.PgPatcher;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

/// <summary>Each program's own earlier output in a modlist, which a layer it made stands in for.</summary>
public sealed class EarlierOutputsTests
{
    private const string Profile = $"{TestAmethyst.Skyrim}/profiles/P";
    private const string Mods = $"{Profile}/mods";

    [Fact]
    public void EachProgramsEarlierOutputIsTheModsHoldingFilesOnlyItsOutputHasAndNotModsShippingItsRulesOrItself()
    {
        using var tree = new TempTree();
        Plugin(tree, "DynDOLOD Output", "DynDOLOD.esm");
        tree.File($"{Mods}/DynDOLOD Output/meshes/terrain/tamriel/objects/tamriel.4.0.0.bto", "lod");
        tree.File($"{Mods}/TexGen Output/textures/DynDOLOD/LOD/TexGen_SSE.ini", "texgen");
        tree.File($"{Mods}/FOLIP/DynDOLOD/DynDOLOD_SSE_TexGen_alpha_folipesp.txt", "rules");
        tree.File($"{Mods}/Pandora Output/Pandora_Engine/ActiveMods.json", "[]");
        tree.File($"{Mods}/Pandora/Pandora_Engine/mod/pandora/patches/0_master.xml", "<patch/>");
        tree.File($"{Profile}/overwrite/pandora_engine/previousoutput.txt", "old");
        tree.File($"{Mods}/PG Output/ParallaxGen_Diff.json", "{}");
        tree.File($"{Mods}/Grass Cache/grass/Tamrielx0001y-002.cgid", "grass");
        tree.File($"{Mods}/World/meshes/terrain/tamriel/tamriel.4.0.0.btr", "terrain");
        tree.File($"{Mods}/World/grass/notes.txt", "not a cache");
        tree.File($"{Profile}/plugins.txt", "*DynDOLOD.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+World\n+Grass Cache\n+PG Output\n+Pandora\n+Pandora Output\n+FOLIP\n+TexGen Output\n+DynDOLOD Output\n"));

        static IEnumerable<string> Named(IReadOnlyList<Superseded> found)
        {
            found.ShouldAllBe(s => s.Kind == SupersededKind.Mod && s.Reason == SupersededReason.EarlierOutput && s.Mod == null);
            return found.Select(s => s.Name);
        }

        Named(LodMaker.Earlier.In(data)).ShouldBe(["DynDOLOD Output", "TexGen Output"], ignoreOrder: true);
        Named(PandoraOutputs.Earlier.In(data)).ShouldBe(["Pandora Output", "overwrite"], ignoreOrder: true);
        Named(MeshPatcher.Earlier.In(data)).ShouldBe(["PG Output"]);
        Named(GrassMaker.Earlier.In(data)).ShouldBe(["Grass Cache"]);
    }

    [Fact]
    public void AToolLayerNamesItsProgramsEarlierOutputAsSupersededButNeverTheProjectsOwnExportHoldingTheSameFiles()
    {
        using var tree = new TempTree();
        var project = Project.New("Patch", null);
        Plugin(tree, "DynDOLOD Output", "DynDOLOD.esm");
        Plugin(tree, "Out", "DynDOLOD.esp");
        tree.File($"{Mods}/Out/{ExportedMods.Marker}", ProjectStamp.Description(project.Id) + "\nDynDOLOD.esp\n");
        tree.File($"{Profile}/plugins.txt", "*DynDOLOD.esm\n*DynDOLOD.esp\n");
        var options = SessionOptions.Default with { Tools = _ => new LayerTool(_ => null, (_, data, _) => LodMaker.Earlier.In(data)) };
        var session = ProjectSession.Open(TestAmethyst.Profile(tree, "+Out\n+DynDOLOD Output\n"), project, tree.Path("project"), [], options: options);
        session.LayerProblems.ShouldBeEmpty();

        var output = new ToolRunner(session, tree.Path("cache")).Run(new ShellTool("true"), null, cancel: TestContext.Current.CancellationToken);
        session.Generate("lod", output.Step());

        var supersedes = session.LayerProblems.ShouldHaveSingleItem().Problem.ShouldBeOfType<LayerSupersedes>();
        supersedes.Items.ShouldBe([new Superseded(SupersededKind.Mod, "DynDOLOD Output", SupersededReason.EarlierOutput)]);
        session.Installed.ShouldNotBeNull().Mods.ShouldBe(["Out"]);
    }

    private static void Plugin(TempTree tree, string mod, string name)
    {
        tree.Dir($"{Mods}/{mod}");
        new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE).WriteToBinary(tree.Path($"{Mods}/{mod}/{name}"));
    }
}
