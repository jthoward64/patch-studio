// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.NpcAppearance;

/// <summary>A Fallout 4 NPC Appearance layer built from a modlist on disk and exported.</summary>
public sealed class Fallout4FaceBuildTests : IDisposable
{
    private static readonly ModKey FaceA = ModKey.FromFileName("FaceA.esp");
    private static readonly ModKey Kept = ModKey.FromFileName("Kept.esp");

    private readonly TempTree _tree = new();
    private readonly Npc _piper;
    private readonly Npc _templated;
    private readonly Npc _nick;
    private readonly Race _human;
    private readonly Race _elf;
    private readonly Race _keptElf;
    private readonly FormList _races;
    private readonly HeadPart _hair;
    private readonly ArmorAddon _elfBody;
    private readonly HeadPart _keptHair;
    private readonly ArmorAddon _keptBody;
    private readonly ProjectSession _session;
    private readonly ProjectSession _withoutFaceA;
    private readonly NpcFaceBuilt _built;

    public Fallout4FaceBuildTests()
    {
        var game = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        _human = game.Races.AddNew("HumanRace");
        _piper = Person(game, "Piper");
        _nick = Person(game, "Nick");
        _templated = Person(game, "Templated");
        _templated.UseTemplateActors = Npc.TemplateActorType.Traits | Npc.TemplateActorType.Stats;
        _templated.DefaultTemplate.SetTo(_piper);
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), "Base.esm"));

        var faceA = new Fallout4Mod(FaceA, Fallout4Release.Fallout4);
        _elf = faceA.Races.AddNew("ElfRace");
        _races = faceA.FormLists.AddNew("FaceA_Races");
        _races.Items.Add(_elf);
        var set = faceA.TextureSets.AddNew("FaceA_HairSet");
        _hair = faceA.HeadParts.AddNew("FaceA_Hair");
        _hair.Model = new Model { File = "FaceA/Hair.nif" };
        _hair.TextureSet.SetTo(set);
        _hair.ValidRaces.SetTo(_races);
        _elfBody = faceA.ArmorAddons.AddNew("FaceA_BodyAA");
        _elfBody.Race.SetTo(_elf);
        _elfBody.WorldModel = new GenderedItem<Model?>(null, new Model { File = @"C:\Projects\Fallout4\Build\PC\Data\MESHES\FaceA\Body.nif" });
        var skin = faceA.Armors.AddNew("FaceA_Skin");
        skin.Armatures.Add(new ArmorAddonModel { ArmorAddon = _elfBody.ToNullableLink<IArmorAddonGetter>() });
        var piper = faceA.Npcs.GetOrAddAsOverride(_piper);
        piper.HeightMin = 1.1f;
        piper.Race.SetTo(_elf);
        piper.HeadParts.Add(_hair);
        piper.Skin.SetTo(skin);
        faceA.Npcs.GetOrAddAsOverride(_templated).HeightMin = 1.2f;
        Write("FaceA", faceA, FaceGen(_piper), "meshes/FaceA/Hair.nif", "meshes/FaceA/Body.nif");

        var kept = new Fallout4Mod(Kept, Fallout4Release.Fallout4);
        _keptElf = kept.Races.AddNew("KeptElfRace");
        var keptRaces = kept.FormLists.AddNew("Kept_Races");
        keptRaces.Items.Add(_keptElf);
        _keptHair = kept.HeadParts.AddNew("Kept_Hair");
        _keptHair.ValidRaces.SetTo(keptRaces);
        _keptBody = kept.ArmorAddons.AddNew("Kept_BodyAA");
        _keptBody.Race.SetTo(_keptElf);
        var keptSkin = kept.Armors.AddNew("Kept_Skin");
        keptSkin.Armatures.Add(new ArmorAddonModel { ArmorAddon = _keptBody.ToNullableLink<IArmorAddonGetter>() });
        var nick = kept.Npcs.GetOrAddAsOverride(_nick);
        nick.HeightMin = 0.9f;
        nick.Race.SetTo(_keptElf);
        nick.HeadParts.Add(_keptHair);
        nick.Skin.SetTo(keptSkin);
        Write("Kept", kept, FaceGen(_nick));
        var later = new Fallout4Mod(ModKey.FromFileName("Later.esp"), Fallout4Release.Fallout4);
        later.Npcs.GetOrAddAsOverride(_nick);
        Write("Later", later);

        _tree.File("plugins.txt", "*Base.esm\n*FaceA.esp\n*Kept.esp\n*Later.esp\n");
        _tree.File("without.txt", "*Base.esm\nFaceA.esp\n*Kept.esp\n*Later.esp\n");
        DataSource Source(string plugins) => new(
            GameRelease.Fallout4, [DataSource.GameLayer(_tree.Path("game"), IdentityMap.Instance), Layer("FaceA"), Layer("Kept"), Layer("Later")], _tree.Path(plugins), [], []);
        var faces = new NpcFaceChoices
        {
            Chosen = new Dictionary<FormKey, NpcFaceChoice> { [_piper.FormKey] = new(FaceA), [_templated.FormKey] = new(FaceA), [_nick.FormKey] = new(Kept) },
            Mods = new Dictionary<string, FaceModSettings>(StringComparer.OrdinalIgnoreCase) { ["Kept"] = new() { KeepAsMaster = true } },
        };
        _session = new ProjectSession(
            GameData.Load(Source("plugins.txt")),
            new Project("P", null, [new RulesLayer("f", "Faces", EspWriter.Id) { Settings = faces }], [new LayerItem("f")]),
            _tree.Path("project"),
            []);
        _session.Activate("f");
        _built = new NpcFaceBuild(_session).Run("f", Mod, TestContext.Current.CancellationToken);
        _session.Rerun("f", _built.Step);
        _withoutFaceA = new ProjectSession(GameData.Load(Source("without.txt")), _session.Project, _tree.Path("project"), []) { BuiltFolder = Mod };
        ExportRun.Write(_withoutFaceA, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
    }

    private string Mod => _tree.Path("out");

    [Fact]
    public void AMergedFaceLinksToCopiesOfItsModsRecordsSoTheModIsNoMasterOfTheOutput()
    {
        using var written = Written();
        var piper = written.Npcs.Single(n => n.FormKey == _piper.FormKey);
        var hair = written.HeadParts.Single(h => h.EditorID == "FaceA_Hair");

        piper.HeightMin.ShouldBe(1.1f);
        piper.HeadParts.Select(h => h.FormKey).ShouldBe([hair.FormKey]);
        hair.FormKey.ModKey.ShouldBe(written.ModKey);
        hair.TextureSet.FormKey.ShouldBe(written.TextureSets.Single(t => t.EditorID == "FaceA_HairSet").FormKey);
        hair.Model!.File!.GivenPath.ShouldBe("FaceA/Hair.nif");
        written.ModHeader.MasterReferences.Select(m => m.Master).ShouldNotContain(FaceA);
    }

    [Fact]
    public void ATickedFieldOffKeepsTheNpcsRaceAndItsHeadPartAndSkinAreGivenThatRace()
    {
        using var written = Written();
        var list = written.FormLists.Single(l => l.EditorID == "FaceA_Races");
        var body = written.ArmorAddons.Single(a => a.EditorID == "FaceA_BodyAA");

        written.Npcs.Single(n => n.FormKey == _piper.FormKey).Race.FormKey.ShouldBe(_human.FormKey);
        written.HeadParts.Single(h => h.EditorID == "FaceA_Hair").ValidRaces.FormKey.ShouldBe(list.FormKey);
        list.Items.Select(i => i.FormKey).ShouldBe([FormKey.Null, _human.FormKey]);
        body.AdditionalRaces.Select(r => r.FormKey).ShouldBe([_human.FormKey]);
        body.Race.FormKey.ShouldBe(FormKey.Null);
    }

    [Fact]
    public void ALinkToARecordOfTheMergedModThatIsNotMergedIsClearedAndNamed() =>
        _built.Problems.OfType<FaceLinkCleared>().Select(p => (p.Record.ToString(), p.Link, p.Mod)).ShouldBe(
            [(_races.FormKey.ToString(), _elf.FormKey, "FaceA"), (_elfBody.FormKey.ToString(), _elf.FormKey, "FaceA")],
            ignoreOrder: true);

    [Fact]
    public void ATemplatedNpcGivenAFaceStopsTakingItsLooksFromItsTemplateAndKeepsTheRest()
    {
        using var written = Written();
        var templated = written.Npcs.Single(n => n.FormKey == _templated.FormKey);

        (templated.HeightMin, templated.UseTemplateActors).ShouldBe((1.2f, Npc.TemplateActorType.Stats));
    }

    [Fact]
    public void AFaceOfAModKeptAsAMasterLinksToItsOwnRecordsAndTheirRacesAreGivenByEdits()
    {
        using var written = Written();
        var nick = written.Npcs.Single(n => n.FormKey == _nick.FormKey);
        var masters = written.ModHeader.MasterReferences.Select(m => m.Master).ToList();

        nick.HeadParts.Select(h => h.FormKey).ShouldBe([_keptHair.FormKey]);
        masters.ShouldContain(Kept);
        written.FormLists.Single(l => l.FormKey.ModKey == Kept).Items.Select(i => i.FormKey).ShouldBe([_keptElf.FormKey, _human.FormKey]);
        written.ArmorAddons.Single(a => a.FormKey == _keptBody.FormKey).AdditionalRaces.Select(r => r.FormKey).ShouldBe([_human.FormKey]);
        _built.Problems.OfType<FaceLinkCleared>().ShouldAllBe(p => p.Mod == "FaceA");
    }

    [Fact]
    public void FaceGenAndTheFilesMergedRecordsNameComeFromTheFaceModIntoTheModWhole()
    {
        File.ReadAllText(Path.Combine(Mod, FaceGen(_piper))).ShouldBe("FaceA");
        File.ReadAllText(Path.Combine(Mod, FaceGen(_nick))).ShouldBe("Kept");
        File.ReadAllText(Path.Combine(Mod, "meshes/FaceA/Hair.nif")).ShouldBe("FaceA");
        new BuiltMod(Mod).Parts[BuiltPart.KeyOf("f")].Files.Keys.ShouldBe([FaceGen(_piper), FaceGen(_nick), "meshes/FaceA/Hair.nif", "meshes/FaceA/Body.nif"], ignoreOrder: true);
        _withoutFaceA.FilesOf(_withoutFaceA.Project.Layers.Single()).Count.ShouldBe(4);
        _built.Problems.OfType<FaceGenMissing>().Select(p => p.Npc).ShouldBe([_templated.FormKey]);
    }

    [Fact]
    public void BuildingAgainGivesTheMergedRecordsTheSameIds()
    {
        FormKey Hair()
        {
            using var written = Written();
            return written.HeadParts.Single(h => h.EditorID == "FaceA_Hair").FormKey;
        }
        var first = Hair();

        _session.Rerun("f", new NpcFaceBuild(_session).Run("f", Mod, TestContext.Current.CancellationToken).Step);
        ExportRun.Write(new ProjectSession(_withoutFaceA.Records.Data, _session.Project, _tree.Path("project"), []) { BuiltFolder = Mod }, ExportFormat.Plugin, new ExportFolder(Mod))
            .Problems.ShouldBeEmpty();

        Hair().ShouldBe(first);
    }

    public void Dispose() => _tree.Dispose();

    private IFallout4ModDisposableGetter Written() => Fallout4Mod.CreateFromBinaryOverlay(Path.Combine(Mod, "P.esp"), Fallout4Release.Fallout4);

    private Npc Person(Fallout4Mod mod, string editorId)
    {
        var npc = mod.Npcs.AddNew(editorId);
        npc.Race.SetTo(_human);
        npc.HeightMin = 1.0f;
        return npc;
    }

    private void Write(string mod, Fallout4Mod plugin, params string[] files)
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
