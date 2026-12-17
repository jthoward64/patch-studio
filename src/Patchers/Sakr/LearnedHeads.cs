// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Sakr;

/// <summary>Which SAKR tags the model learned from tagged outfits decides.</summary>
internal static class LearnedHeads
{
    /// <summary>The model over SAKR's rules: a men's tag shares the women's.</summary>
    public static LearnedKeywords Of(MeshShapeModel model) => new(model, keyword => keyword.Replace("_MALE", "", StringComparison.Ordinal));
}
