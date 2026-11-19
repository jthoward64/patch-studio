// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>RobCo Patcher, as its patcher, writer and runtime layer name it.</summary>
internal static class RobCoFramework
{
    public const string Id = "robco";

    public static FrameworkIdentity Identity { get; } = new(Id, "RobCo Patcher");
}
