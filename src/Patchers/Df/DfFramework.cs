// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Df;

/// <summary>Description Framework, as its patcher, writer and runtime layer name it.</summary>
internal static class DfFramework
{
    public const string Dll = "DescriptionFramework.dll";

    public static FrameworkIdentity Identity { get; } = new("df", "Description Framework");
}
