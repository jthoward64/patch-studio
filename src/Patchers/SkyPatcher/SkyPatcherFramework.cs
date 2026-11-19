// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>SkyPatcher, as its patcher, writer and runtime layer name it.</summary>
internal static class SkyPatcherFramework
{
    public const string Id = "skypatcher";

    public static FrameworkIdentity Identity { get; } = new(Id, "SkyPatcher");
}
