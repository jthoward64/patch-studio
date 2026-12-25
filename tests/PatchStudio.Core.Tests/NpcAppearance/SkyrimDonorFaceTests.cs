// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.NpcAppearance;

/// <summary>A preset NPC no plugin changes, given the face a disabled replacer gives another NPC of another race, as NPC2 does for Immersive
/// Wenches presets.</summary>
public sealed class SkyrimDonorFaceTests : IDisposable
{
    private static readonly ModKey Faces = ModKey.FromFileName("Faces.esp");

    private readonly TempTree _tree = new();
    private readonly Npc _preset;
    private readonly Npc _donor;
    private readonly Race _imperial;
    private readonly Race _nord;
    private readonly DataSource _source;

    public SkyrimDonorFaceTests()
    {
        var game = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        (_nord, _imperial) = (game.Races.AddNew("NordRace"), game.Races.AddNew("ImperialRace"));
        _preset = game.Npcs.AddNew("IW_FACEPRESET_imperial01");
        _preset.Race.SetTo(_imperial);
        _preset.Height = 1.0f;
        _donor = game.Npcs.AddNew("Serana");
        _donor.Race.SetTo(_nord);
        _donor.Height = 1.0f;
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), "Skyrim.esm"));

        var faces = new SkyrimMod(Faces, SkyrimRelease.SkyrimSE);
        var hair = faces.HeadParts.AddNew("Faces_Hair");
        var serana = faces.Npcs.GetOrAddAsOverride(_donor);
        serana.Height = 1.2f;
        serana.HeadParts.Add(hair);
        faces.WriteToBinary(Path.Combine(_tree.Dir("mods/Faces"), Faces.FileName));
        _tree.File($"mods/Faces/{Tint(_donor)}", "Faces");
        WriteFaceGen($"mods/Faces/{FaceGen(_donor)}", $"data\\textures\\actors\\character\\FaceGenData\\FaceTint\\Skyrim.esm\\{_donor.FormKey.ID:X8}.dds");

        _tree.File("plugins.txt", "*Skyrim.esm\n");
        _source = new DataSource(GameRelease.SkyrimSE, [DataSource.GameLayer(_tree.Path("game"), IdentityMap.Instance)], _tree.Path("plugins.txt"), [], [])
        {
            Disabled = [new(DataLayerKind.Mod, _tree.Dir("mods/Faces"), new ModMetadata("Faces"), IdentityMap.Instance)],
        };
    }

    private string Mod => _tree.Path("out");

    [Fact]
    public async Task ThePresetTakesTheDonorsFaceRaceHairAndFaceGenAtItsOwnPathsNamingItsOwnTint()
    {
        var (built, written) = Build(new NpcFaceChoice(Faces) { Donor = _donor.FormKey, TakesRace = true });
        using var _ = written;

        built.Problems.ShouldBeEmpty();
        var preset = written.Npcs.Single();
        (preset.FormKey, preset.Height, preset.Race.FormKey).ShouldBe((_preset.FormKey, 1.2f, _nord.FormKey));
        preset.HeadParts.Single().FormKey.ShouldBe(written.HeadParts.Single(h => h.EditorID == "Faces_Hair").FormKey);
        (await File.ReadAllTextAsync(Path.Combine(Mod, Tint(_preset)), TestContext.Current.CancellationToken)).ShouldBe("Faces");
        File.Exists(Path.Combine(Mod, FaceGen(_donor))).ShouldBeFalse();
        var slots = Slots(Path.Combine(Mod, FaceGen(_preset)));
        slots.ShouldContain($"data\\textures\\actors\\character\\facegendata\\facetint\\Skyrim.esm\\{_preset.FormKey.ID:X8}.dds");
        slots.ShouldNotContain(s => s.Contains($"{_donor.FormKey.ID:X8}", StringComparison.Ordinal));
    }

    [Fact]
    public void KeepingItsRaceLeavesThePresetsRaceAndTakesTheRestOfTheFace()
    {
        var (built, written) = Build(new NpcFaceChoice(Faces) { Donor = _donor.FormKey, TakesRace = false });
        using var _ = written;

        built.Problems.ShouldBeEmpty();
        var preset = written.Npcs.Single();
        (preset.Height, preset.Race.FormKey).ShouldBe((1.2f, _imperial.FormKey));
    }

    public void Dispose() => _tree.Dispose();

    private (NpcFaceBuilt Built, ISkyrimModDisposableGetter Written) Build(NpcFaceChoice choice)
    {
        var session = new ProjectSession(
            GameData.Load(_source),
            new Project("P", null, [new RulesLayer("f", "Faces", EspWriter.Id) { Settings = new NpcFaceChoices { Chosen = new Dictionary<FormKey, NpcFaceChoice> { [_preset.FormKey] = choice } } }], [new LayerItem("f")]),
            _tree.Path("project"),
            []);
        session.Activate("f");
        var built = new NpcFaceBuild(session).Run("f", Mod, TestContext.Current.CancellationToken);
        session.Rerun("f", built.Step);
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
        return (built, SkyrimMod.CreateFromBinaryOverlay(Path.Combine(Mod, "P.esp"), SkyrimRelease.SkyrimSE));
    }

    // a real mesh whose first textured shape names the tint in its face tint slot
    private void WriteFaceGen(string path, string tint)
    {
        using var read = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "assets", "skyrimse", "outfits", "executioner", "boots_1.nif"));
        var file = NifFiles.Load(read);
        var shape = file.GetShapes().First(s => file.GetShader(s) is { HasTextureSet: true });
        file.GetBlock(file.GetShader(shape)!.TextureSetRef)!.Textures[6].Content = tint;
        Directory.CreateDirectory(Path.GetDirectoryName(_tree.Path(path))!);
        file.Save(_tree.Path(path)).ShouldBe(0);
    }

    private static List<string> Slots(string nif)
    {
        using var read = File.OpenRead(nif);
        return [.. NifShapes.Read(read).SelectMany(s => s.Textures)];
    }

    private static string FaceGen(Npc npc) => $"meshes/actors/character/facegendata/facegeom/{npc.FormKey.ModKey.FileName}/{npc.FormKey.ID:X8}.nif";

    private static string Tint(Npc npc) => $"textures/actors/character/facegendata/facetint/{npc.FormKey.ModKey.FileName}/{npc.FormKey.ID:X8}.dds";
}
