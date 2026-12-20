// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using NiflySharp;
using NiflySharp.Blocks;

namespace PatchStudio.Core.Assets;

/// <summary>Where a skinned shape sits: in its bind pose, unless its bones put it somewhere else entirely.</summary>
public static class SkinPlacement
{
    // game units; a skeleton's pose against a mesh's bind pose moves a shape's centre by less
    private const float Disagreement = 20;

    /// <summary>The shape's transform from skin to global space.</summary>
    /// <param name="file">The mesh holding the shape.</param>
    /// <param name="shape">A skinned shape.</param>
    /// <param name="skeleton">The skeleton the game uses.</param>
    /// <param name="centre">The middle of the shape's vertices, in skin space.</param>
    /// <remarks>
    /// The skin's own global-to-skin transform where it has one (Skyrim), as Outfit Studio places it
    /// (<c>AnimSkin::LoadFromNif</c>). Where it has none (Fallout 4), or where the skeleton's bones put the shape's centre
    /// farther than <see cref="Disagreement"/> from it, the median over the skeleton's bones of <c>boneToGlobal * skinToBone</c>,
    /// as the game skins it. The identity when neither is known.
    /// </remarks>
    public static NifTransform ToGlobal(NifFile file, INiShape shape, Skeleton? skeleton, Vector3 centre)
    {
        var skin = file.GetBlock<INiSkin>(shape.SkinInstanceRef);
        var own = skin is NiSkinInstance { Data: { } dataRef } && file.GetBlock(dataRef) is { } data
            ? NifTransform.From(data.SkinTransform.Rotation, data.SkinTransform.Translation, data.SkinTransform.Scale).Inverse()
            : (NifTransform?)null;
        var fit = skeleton is null ? null : BoneFit(file, shape, skin, skeleton);
        return (own, fit) switch
        {
            ({ } o, { } f) when Vector3.Distance(o.Apply(centre), f.Apply(centre)) > Disagreement => f,
            ({ } o, _) => o,
            (null, { } f) => f,
            _ => NifTransform.Identity,
        };
    }

    private static NifTransform? BoneFit(NifFile file, INiShape shape, INiSkin? skin, Skeleton skeleton)
    {
        var skinToBone = SkinToBone(file, skin);
        var names = file.GetShapeBoneNames(shape);
        var each = new List<NifTransform>();
        for (var i = 0; i < names.Count && i < skinToBone.Count; i++)
        {
            if (skeleton.TryGet(names[i], out var boneToGlobal))
            {
                each.Add(boneToGlobal.Compose(skinToBone[i]).Inverse());
            }
        }
        return each.Count > 0 ? MedianTransform.Of(each).Inverse() : null;
    }

    private static List<NifTransform> SkinToBone(NifFile file, INiSkin? skin) => skin switch
    {
        NiSkinInstance { Data: { } dataRef } when file.GetBlock(dataRef) is { BoneList: { } bones } =>
            [.. bones.Select(b => NifTransform.From(b.SkinTransform.Rotation, b.SkinTransform.Translation, b.SkinTransform.Scale))],
        BSSkin_Instance { Data: { } boneRef } when file.GetBlock(boneRef) is { BoneList: { } bones } =>
            [.. bones.Select(b => NifTransform.From(b.Rotation, b.Translation, b.Scale))],
        _ => [],
    };
}
