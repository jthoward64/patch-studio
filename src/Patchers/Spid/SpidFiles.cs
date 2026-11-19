// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>The configs SPID reads, in its order (LookupConfigs.cpp:94, CLibUtil distribution.hpp:29-43).</summary>
internal static class SpidFiles
{
    /// <summary>What a config's name holds.</summary>
    public const string Tag = "_DISTR";

    /// <summary>Loose <c>.ini</c> files directly in the data folder whose name holds <c>_DISTR</c>, the extension compared exactly, in byte order.</summary>
    public static IEnumerable<string> List(IModlistContext modlist) => RootConfigs.List(modlist, Tag);
}
