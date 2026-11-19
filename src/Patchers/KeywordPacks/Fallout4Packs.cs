// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

internal static class Fallout4Packs
{
    private const string Iaf = "Immersive Animation Framework";

    public static readonly IReadOnlyList<KeywordFamily> All =
    [
        new(Iaf, "IAF_", ItemTypes.Ingestible, Plugins: Plugins.Of("ImmersiveAnimationFramework.esp"), Group: "IAF", GroupName: Iaf, Suffix: "Keyword"),
    ];
}
