// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>FormList Manipulator, as its patcher, writer and runtime layer name it.</summary>
internal static class FlmFramework
{
    public const string Id = "flm";

    public static FrameworkIdentity Identity { get; } = new(Id, "FormList Manipulator (FLM)");
}
