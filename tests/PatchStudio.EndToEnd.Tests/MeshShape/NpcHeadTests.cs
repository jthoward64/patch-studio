// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using NiflySharp.Enums;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

/// <summary>An NPC drawn as its FaceGen head, placed with its body on the body's skeleton, from the mod a face is chosen from.</summary>
public sealed class NpcHeadTests
{
    [Fact]
    public void AnNpcIsDrawnAsItsFaceTintedHeadOverTheNeckOfItsWholeBodyAtItsWeight()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "cbbe", "3ba");
        var lydia = game.Master.Npcs.AddNew("Lydia");
        lydia.Race.SetTo(race);
        lydia.Configuration.Flags |= NpcConfiguration.Flag.Female;
        lydia.Weight = 40;
        game.Files("Faces", FaceGen(lydia), Head(Tint(lydia, "faces")));
        game.Files("Winner", FaceGen(lydia), Head(Tint(lydia, "winner")));
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var npc = ListedRecord.Of(session, lydia.FormKey, "Npc");

        var head = ModelAssets.Files(session, npc).ShouldHaveSingleItem();
        (head.Part, head.Sex, head.Weight, head.Mod).ShouldBe((ModelPart.Head, MaleFemaleGender.Female, 40f, null));
        var body = ModelAssets.Body(session, npc).Where(b => b.Sex == MaleFemaleGender.Female).ToList();
        body.ShouldNotBeEmpty();
        head.Skeleton.ShouldBe(body[0].Skeleton);

        var drawn = ModelAssets.Geometry(session, head);
        drawn.ShouldAllBe(p => p.Shape.FaceTint);
        drawn.Select(p => p.Shape.Textures[6]).Distinct().ShouldBe([Tint(lydia, "winner")]);
        var (headMin, headMax) = Bounds(drawn);
        var (bodyMin, bodyMax) = Bounds(body.SelectMany(b => ModelAssets.Geometry(session, b)));
        var centre = (headMin + headMax) / 2;
        var height = bodyMax.Z - bodyMin.Z;
        centre.X.ShouldBeInRange(bodyMin.X, bodyMax.X);
        centre.Y.ShouldBeInRange(bodyMin.Y, bodyMax.Y);
        centre.Z.ShouldBeInRange(bodyMax.Z - (0.15f * height), bodyMax.Z + (0.15f * height));

        var chosen = ModelAssets.Head(session, npc.Record, lydia.FormKey, "Faces");
        ModelAssets.Geometry(session, chosen).Select(p => p.Shape.Textures[6]).Distinct().ShouldBe([Tint(lydia, "faces")]);
    }

    // the vendored hood, a mesh skinned to the head, drawn with the face tint shader naming the tint
    private static byte[] Head(string tint)
    {
        var file = NifFiles.Load(new MemoryStream(TestAssets.Read("skyrimse/outfits/executioner/hood_1.nif")));
        foreach (var shape in file.GetShapes())
        {
            if (file.GetShader(shape) is { HasTextureSet: true } shader)
            {
                shader.ShaderType_SK_FO4 = BSLightingShaderType.FaceTint;
                file.GetBlock(shader.TextureSetRef).Textures[6].Content = tint;
            }
        }
        using var written = new MemoryStream();
        file.Save(written).ShouldBe(0);
        return written.ToArray();
    }

    private static (Vector3 Min, Vector3 Max) Bounds(IEnumerable<MeshPart> parts)
    {
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var part in parts)
        {
            var positions = part.Positions.Span;
            for (var v = 0; v + 2 < positions.Length; v += 3)
            {
                var point = new Vector3(positions[v], positions[v + 1], positions[v + 2]);
                (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
            }
        }
        return (min, max);
    }

    private static string FaceGen(Npc npc) => $"meshes/actors/character/facegendata/facegeom/Skyrim.esm/{npc.FormKey.ID:X8}.nif";

    private static string Tint(Npc npc, string mod) => $"textures\\actors\\character\\facegendata\\facetint\\{mod}\\{npc.FormKey.ID:X8}.dds";
}
