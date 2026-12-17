// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

/// <summary>Vendored armors cast over their naked body kept as a mesh of its own, against the body's shapes cast as the armor's own.</summary>
public sealed class BodyMeshTests
{
    public static TheoryData<string, string, string, string> Wearers { get; } = new()
    {
        { "skyrimse/bodies/3ba/femalebody_1.nif", "skyrimse/skeletons/3ba/skeleton_female.nif", "NPC Root [Root]", "skyrimse/outfits/guard/cuirassf_1.nif" },
        { "skyrimse/bodies/cbbe/femalebody_1.nif", "skyrimse/skeletons/3ba/skeleton_female.nif", "NPC Root [Root]", "skyrimse/outfits/barbarian/torsof_1.nif" },
        { "fallout4/bodies/cbbe/FemaleBody.nif", "fallout4/skeletons/zex/skeleton.nif", "Root", "fallout4/outfits/highschool/FOutfit.nif" },
        { "fallout4/bodies/cbbe/FemaleBody.nif", "fallout4/skeletons/zex/skeleton.nif", "Root", "fallout4/outfits/leggings/leggings.nif" },
    };

    [Theory]
    [MemberData(nameof(Wearers))]
    public void EveryRayMeetsWhatItMeetsWithTheBodyAmongTheArmorsShapes(string bodyFile, string skeletonFile, string root, string armorFile)
    {
        var skeleton = Skeleton.Read(Open(skeletonFile), root);
        List<MeshPart> armor = [.. NifGeometry.Read(Open(armorFile), _ => skeleton)];
        var body = new NakedBody(NifGeometry.Read(Open(bodyFile), _ => skeleton));
        // a side that lets rays through the armor's thighs, so each triangle's sides are checked too
        CastRays[] sets = [new(Around(body)), new(Around(body), new OtherSide(bone => bone.Contains("Thigh", StringComparison.Ordinal), 0))];

        var apart = new MeshShapeCaster(armor, _ => null, body).Cast(sets);
        var together = new MeshShapeCaster([.. armor, .. body.Parts], _ => null).Cast(sets);

        apart.ShouldBe(together);
        apart.Count(h => h.Blocked).ShouldBeGreaterThan(apart.Length / 10);
        apart.Count(h => h.Skin is not null).ShouldBeGreaterThan(apart.Length / 10);
    }

    [Theory]
    [MemberData(nameof(Wearers))]
    public void ClothInTheBodysMeshIsNumberedAfterTheArmorsSoTheArmorsCopyIsMetFirst(string bodyFile, string skeletonFile, string root, string armorFile)
    {
        var skeleton = Skeleton.Read(Open(skeletonFile), root);
        List<MeshPart> armor = [.. NifGeometry.Read(Open(armorFile), _ => skeleton)];
        List<MeshPart> naked = [.. NifGeometry.Read(Open(bodyFile), _ => skeleton)];
        var body = new NakedBody([.. armor, .. naked]);
        CastRays[] sets = [new(Around(body)), new(Around(body), new OtherSide(bone => bone.Contains("Thigh", StringComparison.Ordinal), 0))];

        var apart = new MeshShapeCaster(armor, _ => null, body).Cast(sets);
        var together = new MeshShapeCaster([.. armor, .. armor, .. naked], _ => null).Cast(sets);

        apart.ShouldBe(together);
        apart.Count(h => h.Blocked).ShouldBeGreaterThan(apart.Length / 10);
    }

    private static MemoryStream Open(string relative) => new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", relative)));

    // rays from a cylinder round the body towards its middle, at every height
    private static List<MeshShapeRay> Around(NakedBody body)
    {
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var part in body.Parts)
        {
            var positions = part.Positions.Span;
            for (var v = 0; v + 2 < positions.Length; v += 3)
            {
                var point = new Vector3(positions[v], positions[v + 1], positions[v + 2]);
                (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
            }
        }
        var centre = (min + max) / 2;
        var radius = Math.Max(max.X - min.X, max.Y - min.Y);
        List<MeshShapeRay> rays = [];
        for (var h = 0; h < 60; h++)
        {
            var z = min.Z + ((max.Z - min.Z) * (h + 0.5f) / 60);
            for (var a = 0; a < 72; a++)
            {
                var angle = a * MathF.Tau / 72;
                var origin = new Vector3(centre.X + (radius * MathF.Cos(angle)), centre.Y + (radius * MathF.Sin(angle)), z);
                rays.Add(new MeshShapeRay(origin, Vector3.Normalize(new Vector3(centre.X, centre.Y, z) - origin), 0, radius * 2));
            }
        }
        return rays;
    }
}
