// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>Hair an armor carries, as wigs and hooded hairstyles do: not cloth, so mesh shape rays pass through it.</summary>
public static class HairShapes
{
    /// <summary>
    /// Whether a shape is hair: drawn with the hair tint shader and weighted mostly to the head or to bones swinging free
    /// of it. Some authors tint cloth with the hair shader; that cloth is weighted to the body.
    /// </summary>
    /// <param name="part">The shape.</param>
    /// <param name="swings">Whether a bone swings free of the wearer's body, as hair chains do.</param>
    public static bool Of(MeshPart part, Func<string, bool> swings)
    {
        if (!part.Shape.Hair || part.VertexBones.Length == 0)
        {
            return false;
        }
        var onHead = 0;
        foreach (var bone in part.VertexBones.Span)
        {
            if (bone < part.Bones.Count && (IsHead(part.Bones[bone]) || swings(part.Bones[bone])))
            {
                onHead++;
            }
        }
        return onHead * 2 > part.VertexBones.Length;
    }

    // Skyrim's and Fallout 4's
    private static bool IsHead(string bone) => bone is "NPC Head [Head]" or "Head";
}
