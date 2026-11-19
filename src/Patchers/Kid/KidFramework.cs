// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>Keyword Item Distributor, as its patcher, writer and runtime layer name it.</summary>
internal static class KidFramework
{
    public const string Id = "kid";

    public static FrameworkIdentity Identity { get; } = new(Id, "Keyword Item Distributor (KID)");
}
