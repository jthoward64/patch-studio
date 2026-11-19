// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>Base Object Swapper, as its patcher, writer and runtime layer name it.</summary>
internal static class BosFramework
{
    public const string Id = "bos";

    public static FrameworkIdentity Identity { get; } = new(Id, "Base Object Swapper (BOS)");
}
