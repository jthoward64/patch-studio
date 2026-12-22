// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>The configs BOS reads, in its order (Manager.cpp:16, CLibUtil distribution.hpp:29-43).</summary>
internal static class BosFiles
{
    /// <summary>What a config's name holds.</summary>
    public const string Tag = "_SWAP";

    /// <summary>Loose <c>.ini</c> files directly in the version's folder whose name holds <c>_SWAP</c>, the extension compared exactly, in byte order.</summary>
    public static IEnumerable<string> List(IModlistContext modlist, BosVersion version) => RootConfigs.List(modlist, Tag, version.Folder);
}
