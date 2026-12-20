// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using NiflySharp;
using NiflySharp.Blocks;
using NiflySharp.Structs;
using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

/// <summary>Skinned shapes in their bind pose, unless their bones put them somewhere else entirely.</summary>
public sealed class SkinPlacementTests
{
    private const string Body = "skyrimse/bodies/3ba/femalebody_1.nif";
    private static readonly Skeleton? Bones = Skeleton.Read(Open("skyrimse/skeletons/3ba/skeleton_female.nif"), "NPC Root [Root]");

    [Fact]
    public void AShapeKeptInItsBonesSpaceWithAnIdentitySkinTransformSitsWhereItsBonesPutIt() =>
        ShouldSit(Placed(new Vector3(0, 0, -120)), Placed(Vector3.Zero), Vector3.Zero);

    [Fact]
    public void AShapeItsBonesPutAFewUnitsAwayKeepsItsBindPose()
    {
        var offset = new Vector3(0, 3, -4);
        ShouldSit(Placed(offset), Placed(Vector3.Zero), offset);
    }

    private static List<MeshPart> Placed(Vector3 offset)
    {
        var file = NifFiles.Load(Open(Body));
        foreach (var shape in file.GetShapes().OfType<BSTriShape>())
        {
            Shift(file, shape, offset);
        }
        return [.. NifGeometry.Read(file, _ => Bones)];
    }

    private static void ShouldSit(List<MeshPart> got, List<MeshPart> want, Vector3 by)
    {
        got.Count.ShouldBe(want.Count);
        for (var s = 0; s < want.Count; s++)
        {
            var (g, w) = (got[s].Positions.ToArray(), want[s].Positions.ToArray());
            g.Length.ShouldBe(w.Length);
            for (var i = 0; i < w.Length; i++)
            {
                g[i].ShouldBe(w[i] + by[i % 3], 0.01f);
            }
        }
    }

    // the shape's skin space moved by the offset, its bones compensating and its global-to-skin transform left at the identity, as FaceGen heads keep eyes and mouths
    private static void Shift(NifFile file, BSTriShape shape, Vector3 offset)
    {
        shape.SetVertexPositions([.. shape.VertexPositions.Select(v => v + offset)]);
        var data = file.GetBlock(((NiSkinInstance)file.GetBlock<INiSkin>(shape.SkinInstanceRef)).Data);
        data.SkinTransform = new NiTransform { Rotation = new Matrix33 { M11 = 1, M22 = 1, M33 = 1 }, Translation = Vector3.Zero, Scale = 1 };
        for (var i = 0; i < data.BoneList.Count; i++)
        {
            var bone = data.BoneList[i];
            var t = bone.SkinTransform;
            bone.SkinTransform.Translation = t.Translation - NifTransform.From(t.Rotation, Vector3.Zero, t.Scale).Apply(offset);
            data.BoneList[i] = bone;
        }
    }

    private static MemoryStream Open(string relative) => new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", relative)));
}
