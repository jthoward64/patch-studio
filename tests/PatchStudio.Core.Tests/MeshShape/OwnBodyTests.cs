// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

/// <summary>An armor carrying a body shaped clearly otherwise than the wearer's, as a bust morphed bigger under cups built for it.</summary>
public sealed class OwnBodyTests
{
    private static readonly Skeleton? Bones = Skeleton.Read(Open("skyrimse/skeletons/3ba/skeleton_female.nif"), "NPC Root [Root]");
    private static readonly NakedBody Body = new([.. NifGeometry.Read(Open("skyrimse/bodies/3ba/femalebody_1.nif"), _ => Bones)]);
    private static readonly MeshShapeCheck BreastFronts = new(new SkinArea(BodyPart.Breast, SkinFacing.Front), new Aim(Elevation: 90), new Cone(), MinDistance: 0, MaxDistance: 15);

    // how far the morphed bust stands out from the wearer's
    private const float Morph = 8;

    [Fact]
    public void AnArmorCarryingTheWearersOwnBodyIsMeasuredOnTheWearers() =>
        OwnBody.For(Body, [.. Body.Skin.Select(Copy)]).ShouldBeSameAs(Body);

    [Fact]
    public void AnArmorCarryingABustMorphedBiggerIsMeasuredOnItsOwnBody()
    {
        List<MeshPart> own = [.. Body.Skin.Select(p => Moved(p, BodyPart.Breast, new Vector3(0, Morph, 0)))];

        OwnBody.Distance(own, Body.Skin).ShouldNotBeNull().ShouldBeGreaterThan(OwnBody.Apart);
        var worn = OwnBody.For(Body, own);
        worn.ShouldNotBeSameAs(Body);
        worn.Skin.ShouldBe(own, ignoreOrder: true);
    }

    [Fact]
    public void LegsShapedOtherwiseDoNotMakeTheBodyItsOwn() =>
        OwnBody.For(Body, [.. Body.Skin.Select(p => Moved(p, BodyPart.Calf, new Vector3(0, 0, Morph)))]).ShouldBeSameAs(Body);

    [Fact]
    public void AMorphedBustAloneDoesNotStandInForTheWholeBody()
    {
        List<MeshPart> own = [.. Body.Skin.Select(p => Only(Moved(p, BodyPart.Breast, new Vector3(0, Morph, 0)), BodyPart.Breast))];

        OwnBody.Distance(own, Body.Skin).ShouldNotBeNull().ShouldBeGreaterThan(OwnBody.Apart);
        OwnBody.For(Body, own).ShouldBeSameAs(Body);
    }

    [Fact]
    public void AVertexWeightedToABoneTheMeshLacksIsLeftOut()
    {
        List<MeshPart> own = [.. Body.Skin.Select(p => Moved(p, BodyPart.Breast, new Vector3(0, Morph, 0))).Select(p =>
        {
            var bones = p.VertexBones.ToArray();
            bones[p.Indices.Span[0]] = ushort.MaxValue;
            return p with { VertexBones = bones };
        })];

        OwnBody.For(Body, own).Skin.ShouldBe(own, ignoreOrder: true);
    }

    [Fact]
    public void CupsBuiltForTheMorphedBustCoverItWhenMeasuredOnIt()
    {
        List<MeshPart> own = [.. Body.Skin.Select(p => Moved(p, BodyPart.Breast, new Vector3(0, Morph, 0)))];
        var cups = Cups(own);

        // from the wearer's smaller bust, rays fan out along its skin and pass round cups built further out
        var worn = OwnBody.For(Body, [.. own, cups]);
        var onWearer = Hits(new MeshShapeCaster([.. own, cups], _ => null, Body), Body);
        var onOwn = Hits(new MeshShapeCaster([cups], _ => null, worn), worn);

        Share(onWearer).ShouldBeLessThan(0.5);
        Share(onOwn).ShouldBeGreaterThan(0.75);
    }

    private static double Share(RayHit[] hits) => hits.Count(h => h.Blocked) / (double)hits.Length;

    private static RayHit[] Hits(MeshShapeCaster caster, NakedBody body) => caster.Cast([body.SkinRays(BreastFronts, (SkinArea)BreastFronts.Origin)!]);

    // a slab in front of the bust's skin, a unit clear of it
    private static MeshPart Cups(IReadOnlyList<MeshPart> skin)
    {
        var bust = skin.SelectMany(p => Points(p).Where(v => v.Part == BodyPart.Breast).Select(v => v.Point)).ToList();
        var min = new Vector3(bust.Min(v => v.X), bust.Max(v => v.Y) + 1, bust.Min(v => v.Z));
        var max = new Vector3(bust.Max(v => v.X), bust.Max(v => v.Y) + 2, bust.Max(v => v.Z));
        return Block("Cups", min, max);
    }

    private static MeshPart Copy(MeshPart part) => part with { Positions = part.Positions.ToArray() };

    private static MeshPart Moved(MeshPart part, BodyPart moved, Vector3 by)
    {
        var positions = part.Positions.ToArray();
        foreach (var (index, _) in Points(part).Select((v, i) => (i, v)).Where(p => p.v.Part == moved))
        {
            positions[index * 3] += by.X;
            positions[(index * 3) + 1] += by.Y;
            positions[(index * 3) + 2] += by.Z;
        }
        return part with { Positions = positions };
    }

    // the shape cut down to the triangles whose corners all weigh most to the part
    private static MeshPart Only(MeshPart part, BodyPart kept)
    {
        var parts = Points(part).Select(v => v.Part).ToArray();
        var indices = part.Indices.ToArray();
        List<uint> left = [];
        for (var t = 0; t + 2 < indices.Length; t += 3)
        {
            if (parts[indices[t]] == kept && parts[indices[t + 1]] == kept && parts[indices[t + 2]] == kept)
            {
                left.AddRange(indices.AsSpan(t, 3));
            }
        }
        return part with { Indices = left.ToArray() };
    }

    private static IEnumerable<(Vector3 Point, BodyPart? Part)> Points(MeshPart part)
    {
        var positions = part.Positions.ToArray();
        var bones = part.VertexBones.ToArray();
        for (var i = 0; (i * 3) + 2 < positions.Length; i++)
        {
            yield return (new Vector3(positions[i * 3], positions[(i * 3) + 1], positions[(i * 3) + 2]), i < bones.Length ? SkinSamples.PartOf(part.Bones[bones[i]]) : null);
        }
    }

    private static MemoryStream Open(string relative) => new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", relative)));

    // a box's eight corners, two triangles a face
    private static MeshPart Block(string name, Vector3 min, Vector3 max)
    {
        var positions = new float[24];
        for (var k = 0; k < 8; k++)
        {
            positions[k * 3] = (k & 1) == 0 ? min.X : max.X;
            positions[(k * 3) + 1] = (k & 2) == 0 ? min.Y : max.Y;
            positions[(k * 3) + 2] = (k & 4) == 0 ? min.Z : max.Z;
        }
        uint[] faces = [0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3];
        return new(name, positions, new float[24], new float[16], faces, new NifShape(name, ["cloth.dds"], null, null, false));
    }
}
