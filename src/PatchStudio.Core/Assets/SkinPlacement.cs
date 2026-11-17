// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp;
using NiflySharp.Blocks;

namespace PatchStudio.Core.Assets;

/// <summary>Where a skinned shape sits, as Outfit Studio places it (<c>AnimSkin::LoadFromNif</c>).</summary>
public static class SkinPlacement
{
    /// <summary>The shape's transform from skin to global space.</summary>
    /// <param name="file">The mesh holding the shape.</param>
    /// <param name="shape">A skinned shape.</param>
    /// <param name="skeleton">The skeleton the game uses; needed only where the skin carries no global transform.</param>
    /// <remarks>
    /// The skin's own global-to-skin transform when it has one (Skyrim). Otherwise (Fallout 4) the median over the
    /// skeleton's bones of <c>inverse(boneToGlobal * skinToBone)</c>, or the identity when the skeleton has none of them.
    /// </remarks>
    public static NifTransform ToGlobal(NifFile file, INiShape shape, Skeleton? skeleton)
    {
        var skin = file.GetBlock<INiSkin>(shape.SkinInstanceRef);
        if (skin is NiSkinInstance { Data: { } dataRef } && file.GetBlock(dataRef) is { } data)
        {
            var transform = data.SkinTransform;
            return NifTransform.From(transform.Rotation, transform.Translation, transform.Scale).Inverse();
        }
        if (skin is not BSSkin_Instance { Data: { } boneRef } || file.GetBlock(boneRef) is not { BoneList: { } bones } || skeleton is null)
        {
            return NifTransform.Identity;
        }
        var names = file.GetShapeBoneNames(shape);
        var each = new List<NifTransform>();
        for (var i = 0; i < names.Count && i < bones.Count; i++)
        {
            if (skeleton.TryGet(names[i], out var boneToGlobal))
            {
                var skinToBone = NifTransform.From(bones[i].Rotation, bones[i].Translation, bones[i].Scale);
                each.Add(boneToGlobal.Compose(skinToBone).Inverse());
            }
        }
        return MedianTransform.Of(each).Inverse();
    }
}
