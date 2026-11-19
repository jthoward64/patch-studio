// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>Spell Perk Item Distributor, as its patcher, writer and runtime layer name it.</summary>
internal static class SpidFramework
{
    public const string Id = "spid";

    public static FrameworkIdentity Identity { get; } = new(Id, "Spell Perk Item Distributor (SPID)");
}
