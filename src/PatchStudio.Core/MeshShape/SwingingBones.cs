// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>Bones cloth swings free of the body on: ones the armor brings that the wearer's skeleton lacks, and the skeleton's skirt bones.</summary>
public static partial class SwingingBones
{
    /// <param name="skeleton">The wearer's skeleton; null when it is not known, and then no bone swings.</param>
    public static Func<string, bool> Of(Skeleton? skeleton) =>
        skeleton is null ? _ => false : bone => !skeleton.TryGet(bone, out _) || Skirt().IsMatch(bone);

    // XPMSE's
    [GeneratedRegex(@"^Skirt[FBLR]Bone\d+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Skirt();
}
