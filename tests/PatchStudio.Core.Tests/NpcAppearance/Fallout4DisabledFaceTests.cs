// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.NpcAppearance;

/// <summary>A Fallout 4 face from a disabled mod whose FaceGen is packed in its archive.</summary>
public sealed class Fallout4DisabledFaceTests : IDisposable
{
    private static readonly ModKey Faces = ModKey.FromFileName("Faces.esp");

    private readonly TempTree _tree = new();

    [Fact]
    public void ItsFaceGenIsFoundInItsArchiveAndCopiedIntoTheModWithTheFace()
    {
        var game = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var piper = game.Npcs.AddNew("Piper");
        piper.Race.SetTo(game.Races.AddNew("HumanRace"));
        piper.HeightMin = 1.0f;
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), "Base.esm"));
        var faces = new Fallout4Mod(Faces, Fallout4Release.Fallout4);
        faces.Npcs.GetOrAddAsOverride(piper).HeightMin = 1.1f;
        faces.WriteToBinary(Path.Combine(_tree.Dir("mods/Faces"), "Faces.esp"));
        var faceGen = $"meshes/actors/character/facegendata/facegeom/Base.esm/{piper.FormKey.ID:X8}.nif";
        TestBa2.Write(_tree.Path("mods/Faces/Faces - Main.ba2"), [(faceGen, "packed")]);
        _tree.File("plugins.txt", "*Base.esm\n");
        var source = new DataSource(GameRelease.Fallout4, [DataSource.GameLayer(_tree.Path("game"), IdentityMap.Instance)], _tree.Path("plugins.txt"), [], [])
        {
            Disabled = [new DataLayer(DataLayerKind.Mod, _tree.Path("mods/Faces"), new ModMetadata("Faces"), IdentityMap.Instance)],
        };
        var choices = new NpcFaceChoices { Chosen = new Dictionary<FormKey, NpcFaceChoice> { [piper.FormKey] = new(Faces) } };
        var session = new ProjectSession(
            GameData.Load(source),
            new Project("P", null, [new RulesLayer("f", "Faces", EspWriter.Id) { Settings = choices }], [new LayerItem("f")]),
            _tree.Path("project"),
            []);
        session.Activate("f");

        var option = NpcOptionFinder.Find(session.Records).Single().Options[^1];
        (option.Plugin, option.Disabled, option.FaceGen, option.FaceGenMod).ShouldBe((Faces, true, FaceGenSource.Own, "Faces"));

        var mod = _tree.Path("out");
        var built = new NpcFaceBuild(session).Run("f", mod, TestContext.Current.CancellationToken);
        session.Rerun("f", built.Step);
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(mod)).Problems.ShouldBeEmpty();

        built.Problems.ShouldBeEmpty();
        File.ReadAllText(Path.Combine(mod, faceGen)).ShouldBe("packed");
        using var written = Fallout4Mod.CreateFromBinaryOverlay(Path.Combine(mod, "P.esp"), Fallout4Release.Fallout4);
        written.Npcs.Single().HeightMin.ShouldBe(1.1f);
        written.ModHeader.MasterReferences.Select(m => m.Master).ShouldBe([piper.FormKey.ModKey]);
    }

    public void Dispose() => _tree.Dispose();
}
