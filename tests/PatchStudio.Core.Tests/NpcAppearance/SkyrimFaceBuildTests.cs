// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.NpcAppearance;

/// <summary>A Skyrim NPC Appearance layer built from a modlist on disk and exported.</summary>
public sealed class SkyrimFaceBuildTests : IDisposable
{
    private static readonly ModKey FaceA = ModKey.FromFileName("FaceA.esp");
    private static readonly ModKey Carry = ModKey.FromFileName("Carry.esp");

    private readonly TempTree _tree = new();
    private readonly Npc _lydia;
    private readonly Npc _faendal;
    private readonly Npc _camilla;
    private readonly DataSource _source;
    private readonly ProjectSession _session;
    private readonly Npc _plain;
    private readonly Npc _hulda;
    private readonly Race _nord;
    private readonly NpcFaceBuilt _built;

    public SkyrimFaceBuildTests()
    {
        var game = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        _nord = game.Races.AddNew("NordRace");
        _lydia = Person(game, "Lydia");
        _faendal = Person(game, "Faendal");
        _camilla = Person(game, "Camilla");
        _plain = Person(game, "Plain");
        _hulda = Person(game, "Hulda");
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), "Skyrim.esm"));

        var faceA = new SkyrimMod(FaceA, SkyrimRelease.SkyrimSE);
        var races = faceA.FormLists.AddNew("FaceA_HairRaces");
        var braid = faceA.HeadParts.AddNew("FaceA_Braid");
        braid.Model = new Model { File = "FaceA\\Braid.nif" };
        braid.ValidRaces.SetTo(races);
        var hair = faceA.HeadParts.AddNew("FaceA_Hair");
        hair.Model = new Model { File = "FaceA\\Hair.nif" };
        hair.ValidRaces.SetTo(races);
        var lydia = faceA.Npcs.GetOrAddAsOverride(_lydia);
        lydia.Height = 1.05f;
        lydia.Configuration.Flags |= NpcConfiguration.Flag.Female;
        lydia.HeadParts.Add(hair);
        var camilla = faceA.Npcs.GetOrAddAsOverride(_camilla);
        camilla.Height = 0.95f;
        camilla.HeadParts.Add(braid);
        camilla.HeadParts.Add(new FormKey(FaceA, 0xABC));
        faceA.Npcs.GetOrAddAsOverride(_faendal).Height = 1.1f;
        faceA.Npcs.GetOrAddAsOverride(_hulda).Height = 1.2f;
        Write("FaceA", faceA, FaceGen(_lydia), Tint(_lydia), "meshes/FaceA/Hair.nif", "meshes/FaceA/Braid.nif");
        var carry = new SkyrimMod(Carry, SkyrimRelease.SkyrimSE);
        carry.Npcs.GetOrAddAsOverride(_plain).Name = "Plain Jane";
        carry.Npcs.GetOrAddAsOverride(_hulda).Name = "Hulda";
        Write("Carry", carry);

        _tree.File("plugins.txt", "*Skyrim.esm\n*FaceA.esp\n*Carry.esp\n");
        var faces = new NpcFaceChoices
        {
            Chosen = new Dictionary<FormKey, NpcFaceChoice>
            {
                [_lydia.FormKey] = new(FaceA),
                [_camilla.FormKey] = new(FaceA),
                [_faendal.FormKey] = new(ModKey.FromFileName("Gone.esp")),
                [_plain.FormKey] = new(Carry),
                [_hulda.FormKey] = new(Carry),
            },
            Mods = new Dictionary<string, FaceModSettings>(StringComparer.OrdinalIgnoreCase) { ["FaceA"] = new() { Added = new HashSet<string>(StringComparer.Ordinal) { "Sex" } } },
        };
        var source = _source = new DataSource(
            GameRelease.SkyrimSE, [DataSource.GameLayer(_tree.Path("game"), IdentityMap.Instance), Layer("FaceA"), Layer("Carry")], _tree.Path("plugins.txt"), [], []);
        var session = _session = new ProjectSession(
            GameData.Load(source),
            new Project("P", null, [new RulesLayer("f", "Faces", EspWriter.Id) { Faces = faces }], [new LayerItem("f")]),
            _tree.Path("project"),
            []);
        session.Activate("f");
        _built = new NpcFaceBuild(session).Run("f", Mod, TestContext.Current.CancellationToken);
        session.Rerun("f", _built.Step);
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
    }

    private string Mod => _tree.Path("out");

    [Fact]
    public void AMergedFaceTakesItsTickedFieldsAndCopiesOfItsRecordsWithTheRaceAddedToTheirList()
    {
        using var written = Written();
        var lydia = written.Npcs.Single(n => n.FormKey == _lydia.FormKey);
        var hair = written.HeadParts.Single(h => h.EditorID == "FaceA_Hair");

        (lydia.Height, lydia.Configuration.Flags.HasFlag(NpcConfiguration.Flag.Female)).ShouldBe((1.05f, true));
        lydia.HeadParts.Select(h => h.FormKey).ShouldBe([hair.FormKey]);
        written.FormLists.Single(l => l.FormKey == hair.ValidRaces.FormKey).Items.Select(i => i.FormKey).ShouldBe([_nord.FormKey]);
        written.EnumerateMajorRecords().SelectMany(r => r.EnumerateFormLinks()).Select(l => l.FormKey.ModKey).ShouldNotContain(FaceA);
    }

    [Fact]
    public void ItsFaceGenAndTheFilesItsRecordsNameAreCopiedIntoTheMod()
    {
        foreach (var file in new[] { FaceGen(_lydia), Tint(_lydia), "meshes/FaceA/Hair.nif" })
        {
            File.ReadAllText(Path.Combine(Mod, file)).ShouldBe("FaceA");
        }
        _built.Files.ShouldBe(3);
    }

    [Fact]
    public void AChoiceFromAPluginWithoutTheNpcAndAFaceLinkingToARecordNoPluginHasAreLeftAsTheLoadOrderHasThemAndNamed()
    {
        using var written = Written();

        written.Npcs.Select(n => n.FormKey).ShouldBe([_lydia.FormKey, _hulda.FormKey], ignoreOrder: true);
        _built.Problems.OfType<FaceChoiceGone>().ShouldBe([new FaceChoiceGone(_faendal.FormKey, ModKey.FromFileName("Gone.esp"))]);
        _built.Problems.OfType<FaceLinkMissing>().ShouldBe([new FaceLinkMissing(_camilla.FormKey, new FormKey(FaceA, 0xABC))]);
    }

    [Fact]
    public void AFaceThatCannotBeBuiltGivesTheModNoneOfItsRecordsAndFiles()
    {
        using var written = Written();

        written.HeadParts.Select(h => h.EditorID).ShouldBe(["FaceA_Hair"]);
        File.Exists(Path.Combine(Mod, "meshes/FaceA/Braid.nif")).ShouldBeFalse();
    }

    [Fact]
    public void AChoiceOfAPluginKeepingTheFirstFaceBuildsThatFaceAndOneOfAnNpcNoPluginChangesTheFaceOfSaysItAlreadyLoads()
    {
        using var written = Written();

        written.Npcs.Single(n => n.FormKey == _hulda.FormKey).Height.ShouldBe(1.0f);
        _built.Problems.OfType<FaceAlreadyLoads>().ShouldBe([new FaceAlreadyLoads(_plain.FormKey, Carry)]);
    }

    [Fact]
    public void ABuiltLayerIsOutOfDateForItsSettingsOnceAChoiceChangesAndUpToDateAgainOnUndo()
    {
        _session.StalenessOf("f").Reasons.ShouldBeEmpty();

        var faces = _session.Project.Layers.Single(l => l.Id == "f").Faces!;
        _session.Edit(p => LayerOperations.Choose(p, "f", faces with { Chosen = faces.Chosen.Where(c => c.Key != _lydia.FormKey).ToDictionary() }));
        _session.StalenessOf("f").Reasons.ShouldBe([StaleReason.Settings]);

        _session.Undo();
        _session.StalenessOf("f").Reasons.ShouldBeEmpty();
    }

    [Fact]
    public void ABuiltLayerSavedAndOpenedAgainKeepsItsChoicesAndIsUpToDate()
    {
        var folder = _tree.Path("saved");
        ProjectFolder.Create(folder, _session.Project);

        var again = new ProjectSession(GameData.Load(_source), ProjectFolder.Load(folder).Unwrap().Project, folder, []);

        again.Project.Layers.Single(l => l.Id == "f").Faces!.Chosen.ShouldBe(_session.Project.Layers.Single(l => l.Id == "f").Faces!.Chosen, ignoreOrder: true);
        again.StalenessOf("f").Reasons.ShouldBeEmpty();
    }

    public void Dispose() => _tree.Dispose();

    private ISkyrimModDisposableGetter Written() => SkyrimMod.CreateFromBinaryOverlay(Path.Combine(Mod, "P.esp"), SkyrimRelease.SkyrimSE);

    private Npc Person(SkyrimMod mod, string editorId)
    {
        var npc = mod.Npcs.AddNew(editorId);
        npc.Race.SetTo(_nord);
        npc.Height = 1.0f;
        return npc;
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

    private static string Tint(Npc npc) => $"textures/actors/character/facegendata/facetint/{npc.FormKey.ModKey.FileName}/{npc.FormKey.ID:X8}.dds";
}
