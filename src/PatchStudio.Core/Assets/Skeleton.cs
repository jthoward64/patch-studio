// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp;
using NiflySharp.Blocks;

namespace PatchStudio.Core.Assets;

/// <summary>A skeleton's bones in their rest pose, read from its root down as Outfit Studio reads them.</summary>
public sealed class Skeleton
{
    private readonly Dictionary<string, NifTransform> _bones;

    private Skeleton(Dictionary<string, NifTransform> bones) => _bones = bones;

    /// <summary>The bones' names.</summary>
    public IReadOnlyCollection<string> Bones => _bones.Keys;

    /// <param name="nif">The skeleton mesh.</param>
    /// <param name="root">The bone the skeleton hangs from: <c>NPC Root [Root]</c> in Skyrim, <c>Root</c> in Fallout 4.</param>
    /// <returns>Null when the skeleton has no such bone.</returns>
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static Skeleton? Read(Stream nif, string root)
    {
        var file = new NifFile();
        if (file.Load(nif, new NifFileLoadOptions()) != 0)
        {
            throw new InvalidDataException("The skeleton does not parse.");
        }
        if (file.Blocks.OfType<NiNode>().FirstOrDefault(n => n.Name?.String == root) is not { } node)
        {
            return null;
        }
        var bones = new Dictionary<string, NifTransform>(StringComparer.OrdinalIgnoreCase);
        Walk(file, node, NifTransform.Identity, bones);
        return new Skeleton(bones);
    }

    /// <summary>Where a bone sits: its transform from bone to global space.</summary>
    /// <param name="bone">The bone's name.</param>
    /// <param name="toGlobal">The transform, when the skeleton has the bone.</param>
    public bool TryGet(string bone, out NifTransform toGlobal) => _bones.TryGetValue(bone, out toGlobal);

    private static void Walk(NifFile file, NiNode node, NifTransform parent, Dictionary<string, NifTransform> bones)
    {
        var toGlobal = parent.Compose(NifTransform.From(node.Rotation, node.Translation, node.Scale));
        bones.TryAdd(node.Name.String, toGlobal);
        foreach (var child in node.Children?.References ?? [])
        {
            if (file.GetBlock<NiNode>(child) is { Name.String.Length: > 0 } next)
            {
                Walk(file, next, toGlobal, bones);
            }
        }
    }
}
