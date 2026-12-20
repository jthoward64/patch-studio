// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using NiflySharp;
using NiflySharp.Blocks;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.NpcAppearance;

/// <summary>NPCs whose winning FaceGen mesh lacks a head part their winning record gives them, on a Fallout 4 modlist on disk.</summary>
public sealed class FaceGenScanTests : IDisposable
{
    private readonly TempTree _tree = new();

    [Fact]
    public void AnNpcIsFlaggedForEachHeadPartItsMeshHasNoShapeOfAsTheGameMatchesThem()
    {
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var head = Part(game, "HeadA", HeadPart.TypeEnum.Face, "Head.nif");
        var eyesA = Part(game, "EyesA", HeadPart.TypeEnum.Eyes, "EyesA.nif");
        var eyesB = Part(game, "EyesB", HeadPart.TypeEnum.Eyes, "EyesB.nif");
        var hair = Part(game, "HairA", HeadPart.TypeEnum.Hair, "Hair.nif");
        var hairline = Part(game, "HairA_Line", HeadPart.TypeEnum.Misc, "Hair.nif");
        hair.ExtraParts.Add(hairline);
        var mouth = Part(game, "MouthDefault", HeadPart.TypeEnum.Teeth, "Mouth.nif");
        var race = game.Races.AddNew("HumanRace");
        race.HeadData = new GenderedItem<HeadData?>(new HeadData { HeadParts = [new HeadPartReference { Head = mouth.ToNullableLink<IHeadPartGetter>() }] }, new HeadData());

        Npc Person(string editorId, params HeadPart[] parts)
        {
            var npc = game.Npcs.AddNew(editorId);
            npc.Race.SetTo(race);
            npc.HeadParts.AddRange(parts.Select(p => p.ToLink<IHeadPartGetter>()));
            return npc;
        }
        var matching = Person("Matching", head, eyesA, hair);
        var changed = Person("Changed", head, eyesA, hair);
        var noMouth = Person("NoMouth", head, eyesA, hair);
        var surplus = Person("Surplus", head, eyesA, eyesB, hair);
        var templated = Person("Templated", head, eyesB);
        templated.UseTemplateActors = Npc.TemplateActorType.Traits;
        templated.DefaultTemplate.SetTo(matching);
        Person("Bare", head, eyesB);
        var unreadable = Person("Unreadable", head);
        var lost = Person("Lost", head, eyesA, hair);
        lost.HeadParts.Add(new FormKey(game.ModKey, 0xABC).ToLink<IHeadPartGetter>());
        game.WriteToBinary(Path.Combine(_tree.Dir("game/Data"), "Fallout4.esm"));

        var faces = new Fallout4Mod(ModKey.FromFileName("Faces.esp"), Fallout4Release.Fallout4);
        var newEyes = faces.Npcs.GetOrAddAsOverride(changed);
        newEyes.HeadParts[1] = eyesB.ToLink<IHeadPartGetter>();
        faces.WriteToBinary(_tree.Path("game/Data/Faces.esp"));

        var broken = new Fallout4Mod(ModKey.FromFileName("Broken.esp"), Fallout4Release.Fallout4);
        broken.Races.GetOrAddAsOverride(race).HeadData = null;
        var brokenPath = _tree.Path("game/Data/Broken.esp");
        broken.WriteToBinary(brokenPath);
        var bytes = File.ReadAllBytes(brokenPath);
        var names = bytes.AsSpan().IndexOf("NAME"u8);
        names += 1 + bytes.AsSpan(names + 1).IndexOf("NAME"u8);
        "RBPC"u8.CopyTo(bytes.AsSpan(names));
        File.WriteAllBytes(brokenPath, bytes);

        string[] full = ["HeadA", "EyesA", "HairA", "MouthDefault"];
        Mesh(matching, full);
        Mesh(changed, full);
        Mesh(noMouth, "HeadA", "EyesA", "HairA");
        Mesh(surplus, full);
        Mesh(templated, "HeadA");
        Mesh(lost, "HeadA", "EyesA", "HairA");
        _tree.File(FaceGen(unreadable), "not a mesh");
        _tree.File("plugins.txt", "*Fallout4.esm\n*Faces.esp\n*Broken.esp\n");

        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, _tree.Path("game"), _tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var reading = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword"))).FaceGen();
        var found = reading.Mismatches.ToDictionary(m => m.Npc);

        reading.UnreadablePlugins.ShouldBe([broken.ModKey]);
        found.Keys.ShouldBe([changed.FormKey, noMouth.FormKey, unreadable.FormKey, lost.FormKey], ignoreOrder: true);
        var eyes = found[changed.FormKey];
        (eyes.Winner, eyes.FaceGenMod, eyes.Unreadable).ShouldBe((faces.ModKey, "Data", false));
        eyes.Missing.Select(Of).ShouldBe(["EyesB Eyes own: EyesA"]);
        found[noMouth.FormKey].Missing.Select(Of).ShouldBe(["MouthDefault Teeth race: "]);
        found[unreadable.FormKey].Unreadable.ShouldBeTrue();
        var unresolved = found[lost.FormKey];
        (unresolved.Missing.Count, unresolved.Unresolved.Single(), unresolved.NullLinks).ShouldBe((0, new FormKey(game.ModKey, 0xABC), 0));
    }

    public void Dispose() => _tree.Dispose();

    private static string Of(MissingFacePart part) => $"{part.EditorId} {part.Slot} {(part.FromRace ? "race" : "own")}: {string.Join(", ", part.InMesh)}";

    private static HeadPart Part(Fallout4Mod mod, string editorId, HeadPart.TypeEnum type, string model)
    {
        var part = mod.HeadParts.AddNew(editorId);
        part.Type = type;
        part.Model = new Model { File = $"Actors/Character/{model}" };
        return part;
    }

    private void Mesh(Npc npc, params string[] shapes)
    {
        var nif = new NifFile();
        nif.Create(NiVersion.GetFO4(), withRootNode: true);
        var root = nif.Blocks.OfType<NiNode>().Single();
        foreach (var shape in shapes)
        {
            root.Children.AddBlockRef(nif.AddBlock(new BSTriShape { Name = new NiStringRef(shape) }));
        }
        _tree.Dir(Path.GetDirectoryName(FaceGen(npc))!);
        using var stream = File.Create(_tree.Path(FaceGen(npc)));
        nif.Save(stream);
    }

    private static string FaceGen(Npc npc) => $"game/Data/meshes/actors/character/facegendata/facegeom/{npc.FormKey.ModKey.FileName}/{npc.FormKey.ID:X8}.nif";
}
