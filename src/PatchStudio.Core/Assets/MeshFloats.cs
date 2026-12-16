// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp;
using NiflySharp.Blocks;

namespace PatchStudio.Core.Assets;

/// <summary>Float extra data as HHS 1.9.1 reads it (skeleton.cpp Reader::Visit, GetExtraData): the root's children and theirs, depth first, the root itself never.</summary>
internal static class MeshFloats
{
    public static float? Below(NifFile file, string name)
    {
        var seen = new HashSet<NiNode>(ReferenceEqualityComparer.Instance);
        return file.GetRootNode() is { } root ? Visit(file, root, name, seen) : null;
    }

    private static float? Visit(NifFile file, NiNode node, string name, HashSet<NiNode> seen)
    {
        if (!seen.Add(node))
        {
            return null;
        }
        foreach (var child in node.Children?.GetBlocks(file) ?? [])
        {
            if (child.ExtraDataList?.GetBlocks(file).OfType<NiFloatExtraData>().FirstOrDefault(e => string.Equals(e.Name?.String, name, StringComparison.OrdinalIgnoreCase)) is { } data)
            {
                return data.FloatData;
            }
            if (child is NiNode inner && Visit(file, inner, name, seen) is { } found)
            {
                return found;
            }
        }
        return null;
    }
}
