// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.NpcAppearance.Import;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.NpcAppearance;

/// <summary>EasyNPC's and NPC2's face choices taken in against a modlist with an enabled face mod, a disabled one, and a FaceGen-only one.</summary>
public sealed class NpcChoiceImportTests : IDisposable
{
    private static readonly ModKey Bijin = ModKey.FromFileName("Bijin.esp");
    private static readonly ModKey Pandorable = ModKey.FromFileName("Pandorable.esp");
    private static readonly ModKey Skyrim = ModKey.FromFileName("Skyrim.esm");

    private readonly TempTree _tree = new();
    private readonly FormKey _lydia;
    private readonly FormKey _serana;
    private readonly FormKey _faendal;
    private readonly RecordResolver _records;

    public NpcChoiceImportTests()
    {
        var game = new SkyrimMod(Skyrim, SkyrimRelease.SkyrimSE);
        var (lydia, serana, faendal) = (game.Npcs.AddNew("Lydia"), game.Npcs.AddNew("Serana"), game.Npcs.AddNew("Faendal"));
        (_lydia, _serana, _faendal) = (lydia.FormKey, serana.FormKey, faendal.FormKey);
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), Skyrim.FileName));
        Override(Bijin, lydia, "Bijin");
        Override(Pandorable, serana, "Pandorable");
        _tree.File($"mods/Hairs FaceGen/{FaceGen(_lydia)}", "hairs");
        _tree.File($"mods/Hairs FaceGen/{FaceGen(_serana)}", "hairs");
        _tree.File("plugins.txt", "*Skyrim.esm\n*Bijin.esp\n");
        var source = new DataSource(GameRelease.SkyrimSE, [DataSource.GameLayer(_tree.Path("game"), IdentityMap.Instance), Layer("Bijin"), Layer("Hairs FaceGen")], _tree.Path("plugins.txt"), [], [])
        {
            Disabled = [Layer("Pandorable")],
        };
        _records = new RecordResolver(GameData.Load(source), RecordKinds.For(GameRelease.SkyrimSE));
    }

    [Fact]
    public void AnEasyNpcProfileGivesEachNpcItsFacePluginWithItsFaceModsFaceGenAndListsWhatItCannotPlace()
    {
        var imported = Import("profile.txt", $"""
            Skyrim.esm#{_lydia.ID:X6}=Skyrim.esm|Bijin.esp|::123//Hairs FaceGen
            Skyrim.esm#{_serana.ID:X6}=Pandorable.esp|Pandorable.esp|::9//Nope
            Skyrim.esm#ABCDEF=Skyrim.esm|Bijin.esp|
            Skyrim.esm#{_faendal.ID:X6}=Skyrim.esm|Missing.esp|
            """);

        imported.Tool.ShouldBe(NpcChoiceTool.EasyNpc);
        Chosen(imported).ShouldBe([(_lydia, new NpcFaceChoice(Bijin, "Hairs FaceGen")), (_serana, new NpcFaceChoice(Pandorable))], ignoreOrder: true);
        imported.Problems.Select(p => (p.Problem, p.Npc, p.Named)).ShouldBe(
            [(NpcImportProblem.NoFaceGen, _serana, "Nope"), (NpcImportProblem.NoNpc, new FormKey(Skyrim, 0xABCDEF), "Bijin.esp"), (NpcImportProblem.NoFace, _faendal, "Missing.esp")]);
        imported.Problems.Single(p => p.Npc == _faendal).EditorId.ShouldBe("Faendal");
        imported.OtherDefaults.ShouldBe(2);
    }

    [Fact]
    public void EasyNpcsAutosaveTakesEachNpcsLastChangeOfEachField()
    {
        static string Line(FormKey npc, string field, string? value) =>
            $$"""{"master":"Skyrim.esm","id":"{{npc.ID:X6}}","time":"2021-08-01T12:00:00.0000000-07:00","field":"{{field}}","oldValue":null,"newValue":{{(value is null ? "null" : $"\"{value}\"")}}}""";

        var imported = Import("Profile.log", string.Join('\n', Line(_lydia, "FacePlugin", "Skyrim.esm"), Line(_lydia, "FaceMod", "::1//Hairs FaceGen"), Line(_lydia, "FacePlugin", "Bijin.esp"), Line(_lydia, "FaceMod", null)));

        imported.Tool.ShouldBe(NpcChoiceTool.EasyNpc);
        Chosen(imported).ShouldBe([(_lydia, new NpcFaceChoice(Bijin))]);
        imported.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void Npc2sSettingsTakeTheAppearanceModsPluginAndLatestFolderBorrowedFacesAndFaceGenOnlyMods()
    {
        var imported = Import("Settings.json", $$"""
            {
              "ModSettings": [
                { "DisplayName": "Bijin Wives", "CorrespondingModKeys": ["Bijin.esp"], "ResourceOnlyModKeys": [], "CorrespondingFolderPaths": ["S:\\mods\\Bijin", "S:\\mods\\Hairs FaceGen"], "IsFaceGenOnlyEntry": false, "FaceGenOnlyNpcFormKeys": [], "NpcPluginDisambiguation": {} },
                { "DisplayName": "Pandorable", "CorrespondingModKeys": ["Pandorable.esp"], "CorrespondingFolderPaths": ["S:\\mods\\Pandorable"] },
                { "DisplayName": "Hairs", "CorrespondingModKeys": [], "CorrespondingFolderPaths": ["S:\\mods\\Hairs FaceGen"], "IsFaceGenOnlyEntry": true }
              ],
              "SelectedAppearanceMods": {
                "{{_lydia}}": { "Item1": "Bijin Wives", "Item2": "{{_lydia}}" },
                "{{_faendal}}": { "Item1": "Pandorable", "Item2": "{{_serana}}" },
                "{{_serana}}": { "Item1": "Hairs", "Item2": "{{_serana}}" }
              }
            }
            """);

        imported.Tool.ShouldBe(NpcChoiceTool.Npc2);
        Chosen(imported).ShouldBe(
            [(_lydia, new NpcFaceChoice(Bijin, "Hairs FaceGen")), (_faendal, new NpcFaceChoice(Pandorable) { Donor = _serana }), (_serana, new NpcFaceChoice(Skyrim))], ignoreOrder: true);
        imported.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void Npc2sExportedChoicesFindTheFaceByModAndItsTokenByPlugin()
    {
        var exported = Import("MyNpcChoices.json", $$"""{ "{{_lydia}}": { "ModName": "Bijin", "SourceNpcFormKey": "{{_lydia}}" }, "{{_faendal}}": { "ModName": "Elsewhere", "SourceNpcFormKey": null } }""");
        var token = Import("NPC_Token.json", $$"""{ "ProcessedNpcs": { "{{_faendal}}": { "ModName": "Pandorable", "SourceNpcFormKey": "{{_serana}}", "AppearancePlugin": "Pandorable.esp", "OutputPlugin": "NPC.esp" } } }""");

        Chosen(exported).ShouldBe([(_lydia, new NpcFaceChoice(Bijin))]);
        exported.Problems.Select(p => (p.Problem, p.Npc, p.Named)).ShouldBe([(NpcImportProblem.NoFace, _faendal, "Elsewhere")]);
        Chosen(token).ShouldBe([(_faendal, new NpcFaceChoice(Pandorable) { Donor = _serana })]);
    }

    [Fact]
    public void AFileOfNeitherToolIsNotRead()
    {
        ImportedFaces.Read(_tree.File("notes.txt", "nothing here\n")).ShouldBeNull();
        ImportedFaces.Read(_tree.File("other.json", """{ "Name": "x" }""")).ShouldBeNull();
    }

    public void Dispose() => _tree.Dispose();

    private NpcImported Import(string name, string text) => NpcChoiceImport.Resolve(_records, ImportedFaces.Read(_tree.File(name, text)).ShouldNotBeNull());

    private static (FormKey, NpcFaceChoice)[] Chosen(NpcImported imported) => [.. imported.Choices.Chosen.Select(c => (c.Key, c.Value))];

    private void Override(ModKey plugin, Npc npc, string mod)
    {
        var face = new SkyrimMod(plugin, SkyrimRelease.SkyrimSE);
        face.Npcs.GetOrAddAsOverride(npc).Height = 1.1f;
        face.WriteToBinary(Path.Combine(_tree.Dir($"mods/{mod}"), plugin.FileName));
        _tree.File($"mods/{mod}/{FaceGen(npc.FormKey)}", mod);
    }

    private DataLayer Layer(string mod) => new(DataLayerKind.Mod, _tree.Dir($"mods/{mod}"), new ModMetadata(mod), IdentityMap.Instance);

    private static string FaceGen(FormKey npc) => $"meshes/actors/character/facegendata/facegeom/{npc.ModKey.FileName}/{npc.ID:X8}.nif";
}
