// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.NpcAppearance;

/// <summary>The faces each NPC of a Fallout 4 modlist on disk can take.</summary>
public sealed class NpcOptionFinderTests : IDisposable
{
    private readonly TempTree _tree = new();

    private readonly Npc _piper;
    private readonly Npc _nick;
    private readonly Npc _templated;
    private readonly Npc _robot;
    private readonly Npc _fixed;
    private readonly Npc _restored;
    private readonly Npc _following;
    private readonly Race _human;
    private readonly Race _elf;
    private readonly IReadOnlyList<NpcOptions> _found;

    public NpcOptionFinderTests()
    {
        var game = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        _human = game.Races.AddNew("HumanRace");
        _piper = Person(game, "Piper", 1.0f);
        _nick = Person(game, "Nick", 1.0f);
        _templated = Person(game, "Templated", 1.0f);
        _templated.UseTemplateActors = Npc.TemplateActorType.Traits;
        _templated.DefaultTemplate.SetTo(_piper);
        Person(game, "Plain", 1.0f);
        _robot = Person(game, "Robot", 1.0f);
        _fixed = Person(game, "Fixed", 1.0f);
        _restored = Person(game, "Restored", 1.0f);
        _following = Person(game, "Following", 1.0f);
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), "Base.esm"));
        var dlc = Plugin("DLC.esm");
        Face(dlc, _robot, 1.3f).Race.SetTo(dlc.Races.AddNew("DlcRace"));
        dlc.WriteToBinary(_tree.Path("game/Data/DLC.esm"));
        TestBa2.Write(_tree.Path("game/Data/Base - Main.ba2"), [(FaceGen(_piper), "base"), (FaceGen(_nick), "base")]);

        var faceA = Plugin("FaceA.esp");
        Face(faceA, _piper, 1.1f);
        Face(faceA, _templated, 1.1f).Name = "Templated";
        Face(faceA, _restored, 1.1f);
        Face(faceA, _following, 1.1f);
        Write("FaceA", faceA, FaceGen(_piper));

        var carry = Plugin("Carry.esp");
        Face(carry, _piper, 1.1f).Name = "Piper Wright";
        carry.Npcs.GetOrAddAsOverride(_nick).Name = "Nick Valentine";
        carry.Npcs.GetOrAddAsOverride(_fixed).HeadParts.Add(carry.HeadParts.AddNew("FixedEyes"));
        carry.Npcs.GetOrAddAsOverride(_restored);
        var following = carry.Npcs.GetOrAddAsOverride(_following);
        following.UseTemplateActors = Npc.TemplateActorType.Traits;
        following.DefaultTemplate.SetTo(_piper);
        Write("Carry", carry);

        var raceMod = Plugin("RaceMod.esp");
        _elf = raceMod.Races.AddNew("ElfRace");
        Face(raceMod, _nick, 1.2f).Race.SetTo(_elf);
        Write("RaceMod", raceMod);

        _tree.File($"mods/Pack/{FaceGen(_piper)}", "pack");
        _tree.File("plugins.txt", "*Base.esm\n*DLC.esm\n*FaceA.esp\n*Carry.esp\n*RaceMod.esp\n");
        var source = new DataSource(
            GameRelease.Fallout4,
            [DataSource.GameLayer(_tree.Path("game"), IdentityMap.Instance), Layer("FaceA"), Layer("Carry"), Layer("RaceMod"), Layer("Pack")],
            _tree.Path("plugins.txt"),
            [],
            []);
        _found = NpcOptionFinder.Find(new RecordResolver(GameData.Load(source), RecordKinds.For(GameRelease.Fallout4)));
    }

    [Fact]
    public void EveryNpcIsListedOneNoOverrideChangesWithItsOwnFaceAlone()
    {
        _found.Select(n => n.EditorId).ShouldBe(["Piper", "Nick", "Templated", "Plain", "Robot", "Fixed", "Restored", "Following"], ignoreOrder: true);
        _found.Single(n => n.EditorId == "Plain").Options.Select(o => (o.Plugin, o.ChangesFace)).ShouldBe([(ModKey.FromFileName("Base.esm"), true)]);
    }

    [Fact]
    public void APatchCarryingAFaceForwardIsTheSameAsItsSourceAndAPackGivesFaceGenWhereItsModShipsNone()
    {
        var piper = Found(_piper);

        piper.Options.Select(o => o.Changes).ShouldBe([[], ["HeightMin"], ["HeightMin"]]);
        piper.Options.Select(Unchanged).ShouldBe(
        [
            new NpcOption(_piper.FormKey.ModKey, "Data", FaceGenSource.Own, "Data", null, [], _human.FormKey, null),
            new NpcOption(ModKey.FromFileName("FaceA.esp"), "FaceA", FaceGenSource.Own, "FaceA", null, [], _human.FormKey, null),
            new NpcOption(ModKey.FromFileName("Carry.esp"), "Carry", FaceGenSource.Pack, "Pack", ModKey.FromFileName("FaceA.esp"), [], _human.FormKey, null),
        ]);
        (piper.Winner, piper.WinningFaceGenMod, piper.Template).ShouldBe((ModKey.FromFileName("Carry.esp"), "Pack", null));
    }

    [Fact]
    public void AnOverrideChangingOnlyHeadPartsIsAnOptionThatDoesNotChangeTheFace()
    {
        var found = Found(_fixed);

        found.Options.Select(o => (o.Plugin.FileName.String, o.ChangesFace)).ShouldBe([("Base.esm", true), ("Carry.esp", false)]);
        found.Options[1].Changes.ShouldBe(["HeadParts"]);
        Found(_piper).Options.ShouldAllBe(o => o.ChangesFace);
    }

    [Fact]
    public void AnNpcIsNamedAsItsWinningVersionNamesIt() => (Found(_piper).Name, Found(_robot).Name).ShouldBe(("Piper Wright", null));

    [Fact]
    public void AFaceOnARaceOnlyItsModAddsIsFlaggedWithTheRaceTheNpcHasWithoutIt()
    {
        var nick = Found(_nick);

        nick.Options.Select(o => o.Plugin.FileName.String).ShouldBe(["Base.esm", "RaceMod.esp"]);
        Unchanged(nick.Options[1]).ShouldBe(new NpcOption(ModKey.FromFileName("RaceMod.esp"), "RaceMod", FaceGenSource.None, null, null, [], _elf.FormKey, _human.FormKey));
        nick.Options[1].Changes.ShouldBe(["HeightMin"]);
        nick.WinningFaceGenMod.ShouldBe("Data");
    }

    [Fact]
    public void AFaceOnARaceOnlyTheGamesOwnDataAddsIsNotFlaggedSinceItCannotBeTurnedOff() =>
        Found(_robot).Options.Select(o => (o.Mod, o.WillBeRace)).ShouldBe([("Data", null), ("Data", null)]);

    [Fact]
    public void ATemplatedNpcNamesWhereItsWinningVersionTakesItsFaceFrom()
    {
        var templated = Found(_templated);

        (templated.Template, templated.WinningFaceGenMod).ShouldBe((_piper.FormKey, null));
        templated.Options.Select(o => o.FaceGen).ShouldBe([FaceGenSource.None, FaceGenSource.None]);
    }

    [Fact]
    public void APatchPuttingTheFirstFaceBackIsTheWinnerThoughNotAnOption()
    {
        var restored = Found(_restored);

        restored.Winner.ShouldBe(ModKey.FromFileName("Carry.esp"));
        restored.Options.Select(o => o.Plugin.FileName.String).ShouldBe(["Base.esm", "FaceA.esp"]);
    }

    [Fact]
    public void AWinnerOnlyMakingAnNpcFollowATemplateIsWhereItsTemplateComesFrom()
    {
        var following = Found(_following);

        (following.Winner, following.Template).ShouldBe((ModKey.FromFileName("Carry.esp"), _piper.FormKey));
        following.Options.Select(o => o.Plugin.FileName.String).ShouldBe(["Base.esm", "FaceA.esp"]);
    }

    public void Dispose() => _tree.Dispose();

    // records compare lists by reference, so the changed fields are checked on their own
    private static NpcOption Unchanged(NpcOption option) => option with { Changes = [] };

    private NpcOptions Found(Npc npc) => _found.Single(n => n.Npc == npc.FormKey);

    private Npc Person(Fallout4Mod mod, string editorId, float height)
    {
        var npc = mod.Npcs.AddNew(editorId);
        npc.Race.SetTo(_human);
        npc.HeightMin = height;
        return npc;
    }

    private static Fallout4Mod Plugin(string file) => new(ModKey.FromFileName(file), Fallout4Release.Fallout4);

    private static Npc Face(Fallout4Mod mod, Npc npc, float height)
    {
        var face = mod.Npcs.GetOrAddAsOverride(npc);
        face.HeightMin = height;
        return face;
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
