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

/// <summary>A Skyrim face from a disabled mod, its head part in another disabled mod, offered and built into the exported mod.</summary>
public sealed class SkyrimDisabledFaceTests : IDisposable
{
    private static readonly ModKey Faces = ModKey.FromFileName("Faces.esp");
    private static readonly ModKey Resources = ModKey.FromFileName("Resources.esp");
    private static readonly ModKey Loaded = ModKey.FromFileName("Loaded.esp");

    private readonly TempTree _tree = new();
    private readonly Npc _lydia;
    private readonly ProjectSession _session;

    public SkyrimDisabledFaceTests()
    {
        var game = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var nord = game.Races.AddNew("NordRace");
        _lydia = game.Npcs.AddNew("Lydia");
        _lydia.Race.SetTo(nord);
        _lydia.Height = 1.0f;
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), "Skyrim.esm"));

        var resources = new SkyrimMod(Resources, SkyrimRelease.SkyrimSE);
        var set = resources.TextureSets.AddNew("Res_HairSet");
        set.Diffuse = "Res\\Hair_d.dds";
        var hair = resources.HeadParts.AddNew("Res_Hair");
        hair.Model = new Model { File = "Res\\Hair.nif" };
        hair.TextureSet.SetTo(set);
        Write("Resources", resources, "meshes/Res/Hair.nif", "textures/Res/Hair_d.dds");

        var faces = new SkyrimMod(Faces, SkyrimRelease.SkyrimSE);
        var lydia = faces.Npcs.GetOrAddAsOverride(_lydia);
        lydia.Height = 1.05f;
        lydia.HeadParts.Add(hair);
        Write("Faces", faces, FaceGen(_lydia));

        var loaded = new SkyrimMod(Loaded, SkyrimRelease.SkyrimSE);
        loaded.Npcs.GetOrAddAsOverride(_lydia).Height = 0.95f;
        Write("Loaded", loaded);

        _tree.File("plugins.txt", "*Skyrim.esm\n*Loaded.esp\n");
        var source = new DataSource(
            GameRelease.SkyrimSE, [DataSource.GameLayer(_tree.Path("game"), IdentityMap.Instance), Layer("Loaded")], _tree.Path("plugins.txt"), [], [])
        {
            Disabled = [Layer("Resources"), Layer("Faces")],
        };
        var choices = new NpcFaceChoices
        {
            Chosen = new Dictionary<FormKey, NpcFaceChoice> { [_lydia.FormKey] = new(Faces) },
            Mods = new Dictionary<string, FaceModSettings>(StringComparer.OrdinalIgnoreCase) { ["Faces"] = new() { KeepAsMaster = true } },
        };
        _session = new ProjectSession(
            GameData.Load(source),
            new Project("P", null, [new RulesLayer("f", "Faces", EspWriter.Id) { Settings = choices }], [new LayerItem("f")]),
            _tree.Path("project"),
            []);
        _session.Activate("f");
    }

    private string Mod => _tree.Path("out");

    [Fact]
    public void AFaceFromADisabledModIsOfferedMarkedWithItsOwnFaceGenAndTheLoadedPluginStillWins()
    {
        var lydia = NpcOptionFinder.Find(_session.Records).Single(n => n.Npc == _lydia.FormKey);

        lydia.Options.Select(o => (o.Plugin, o.Mod, o.Disabled)).ShouldBe([(_lydia.FormKey.ModKey, "Data", false), (Loaded, "Loaded", false), (Faces, "Faces", true)]);
        (lydia.Options[^1].FaceGen, lydia.Options[^1].FaceGenMod).ShouldBe((FaceGenSource.Own, "Faces"));
        lydia.Winner.ShouldBe(Loaded);
    }

    [Fact]
    public void ItIsMergedWithWhatItReachesInOtherDisabledModsWhateverItsSettingsSaySoNoDisabledPluginIsAMaster()
    {
        var built = new NpcFaceBuild(_session).Run("f", Mod, TestContext.Current.CancellationToken);
        _session.Rerun("f", built.Step);
        ExportRun.Write(_session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();

        using var written = SkyrimMod.CreateFromBinaryOverlay(Path.Combine(Mod, "P.esp"), SkyrimRelease.SkyrimSE);
        var hair = written.HeadParts.Single();
        var lydia = written.Npcs.Single();
        (lydia.Height, lydia.HeadParts.Single().FormKey).ShouldBe((1.05f, hair.FormKey));
        hair.TextureSet.FormKey.ShouldBe(written.TextureSets.Single(t => t.EditorID == "Res_HairSet").FormKey);
        written.ModHeader.MasterReferences.Select(m => m.Master).ShouldBe([_lydia.FormKey.ModKey, Loaded], ignoreOrder: true);
        built.Problems.ShouldBeEmpty();
        foreach (var (file, mod) in new[] { (FaceGen(_lydia), "Faces"), ("meshes/Res/Hair.nif", "Resources"), ("textures/Res/Hair_d.dds", "Resources") })
        {
            File.ReadAllText(Path.Combine(Mod, file)).ShouldBe(mod);
        }
    }

    public void Dispose() => _tree.Dispose();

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
