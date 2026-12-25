// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.NpcAppearance;

/// <summary>A merged Skyrim face beside a disabled mod of no part in it, which overrides the face's records and a vanilla one and has files at the paths they name.</summary>
public sealed class SkyrimUnrelatedDisabledModTests : IDisposable
{
    private static readonly ModKey Faces = ModKey.FromFileName("Faces.esp");

    private readonly TempTree _tree = new();
    private readonly SkyrimMod _game = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly Npc _lydia;
    private readonly HeadPart _brows;
    private Project _project;

    public SkyrimUnrelatedDisabledModTests()
    {
        _lydia = _game.Npcs.AddNew("Lydia");
        _lydia.Race.SetTo(_game.Races.AddNew("NordRace"));
        _lydia.Height = 1.0f;
        _brows = _game.HeadParts.AddNew("Brows");
        _brows.Model = new Model { File = "Game\\Brows.nif" };
        _game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), "Skyrim.esm"));
        _tree.File("game/Data/textures/shared/Hair_d.dds", "game");
        _tree.File("game/Data/meshes/Game/Brows.nif", "game");

        var faces = new SkyrimMod(Faces, SkyrimRelease.SkyrimSE);
        var set = faces.TextureSets.AddNew("Faces_Set");
        set.Diffuse = "Shared\\Hair_d.dds";
        set.NormalOrGloss = "Shared\\Hair_n.dds";
        var hair = faces.HeadParts.AddNew("Faces_Hair");
        hair.Name = "Faces";
        hair.Model = new Model { File = "Faces\\Hair.nif" };
        hair.TextureSet.SetTo(set);
        var lydia = faces.Npcs.GetOrAddAsOverride(_lydia);
        lydia.Height = 1.05f;
        lydia.HeadParts.Add(hair);
        lydia.HeadParts.Add(_brows);
        Write("Faces", faces, FaceGen(_lydia), "meshes/Faces/Hair.nif");

        var old = new SkyrimMod(ModKey.FromFileName("Old.esp"), SkyrimRelease.SkyrimSE);
        old.HeadParts.GetOrAddAsOverride(hair).Name = "Old";
        old.HeadParts.GetOrAddAsOverride(_brows).Name = "Old";
        _project = new Project("P", null, [new RulesLayer("f", "Faces", EspWriter.Id) { Settings = new NpcFaceChoices { Chosen = new Dictionary<FormKey, NpcFaceChoice> { [_lydia.FormKey] = new(Faces) } } }], [new LayerItem("f")]);
        Write("Old", old, "textures/shared/Hair_d.dds", "textures/shared/Hair_n.dds", "meshes/Faces/Hair.nif", "meshes/Game/Brows.nif");
    }

    private string Mod => _tree.Path("out");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ItGivesOnlyTheFilesNeitherTheFaceModNorTheLoadOrderHas(bool enabled)
    {
        Build(enabled);

        Directory.Exists(Path.Combine(Mod, "meshes/Game")).ShouldBeFalse();
        File.Exists(Path.Combine(Mod, "textures/shared/Hair_d.dds")).ShouldBeFalse();
        File.ReadAllText(Path.Combine(Mod, "meshes/Faces/Hair.nif")).ShouldBe("Faces");
        File.ReadAllText(Path.Combine(Mod, "textures/shared/Hair_n.dds")).ShouldBe("Old");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheFaceModsRecordIsItsOwnAndTheLoadOrdersStaysLinked(bool enabled)
    {
        Build(enabled);

        using var written = SkyrimMod.CreateFromBinaryOverlay(Path.Combine(Mod, "P.esp"), SkyrimRelease.SkyrimSE);
        var hair = written.HeadParts.ShouldHaveSingleItem();
        hair.Name?.String.ShouldBe("Faces");
        written.Npcs.Single().HeadParts.Select(h => h.FormKey).ShouldBe([hair.FormKey, _brows.FormKey], ignoreOrder: true);
    }

    [Fact]
    public void BuildingAgainWithTheExportedModInstalledGivesTheSameFiles()
    {
        Build(enabled: true);
        var first = Files();

        Build(enabled: true, installed: true);

        Files().ShouldBe(first);
        first.ShouldContain("textures/shared/Hair_n.dds");
    }

    public void Dispose() => _tree.Dispose();

    private IReadOnlyList<string> Files() =>
        [.. Directory.EnumerateFiles(Mod, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Mod, f).Replace('\\', '/')).Order(StringComparer.Ordinal)];

    private void Build(bool enabled, bool installed = false)
    {
        _tree.File("plugins.txt", $"*Skyrim.esm\n{(enabled ? "*Faces.esp\n" : "")}{(installed ? "*P.esp\n" : "")}");
        List<DataLayer> loaded = [DataSource.GameLayer(_tree.Path("game"), IdentityMap.Instance)];
        if (enabled)
        {
            loaded.Add(Layer("Faces"));
        }
        if (installed)
        {
            loaded.Add(new DataLayer(DataLayerKind.Mod, Mod, new ModMetadata("P"), IdentityMap.Instance));
        }
        // last, so of the disabled mods it is the one that would win
        var source = new DataSource(GameRelease.SkyrimSE, loaded, _tree.Path("plugins.txt"), [], [])
        {
            Disabled = enabled ? [Layer("Old")] : [Layer("Faces"), Layer("Old")],
        };
        var session = ProjectSession.Open(source, _project, _tree.Path("project"), []);
        session.Activate("f");
        var built = new NpcFaceBuild(session).Run("f", Mod, TestContext.Current.CancellationToken);
        built.Problems.ShouldBeEmpty();
        session.Rerun("f", built.Step);
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
        _project = session.Project;
    }

    private void Write(string mod, SkyrimMod plugin, params string[] files)
    {
        plugin.WriteToBinary(Path.Combine(_tree.Dir($"mods/{mod}"), plugin.ModKey.FileName));
        foreach (var file in files)
        {
            _tree.File($"mods/{mod}/{file}", mod);
        }
    }

    private DataLayer Layer(string mod) => new(DataLayerKind.Mod, _tree.Dir($"mods/{mod}"), new ModMetadata(mod), IdentityMap.Instance);

    private static string FaceGen(Npc npc) => $"meshes/actors/character/facegendata/facegeom/{npc.FormKey.ModKey.FileName}/{npc.FormKey.ID:X8}.nif";
}
