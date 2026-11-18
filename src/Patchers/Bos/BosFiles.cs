// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Bos;

/// <summary>The configs BOS reads, in its order (Manager.cpp:16, CLibUtil distribution.hpp:29-43).</summary>
internal static class BosFiles
{
    /// <summary>Loose <c>.ini</c> files directly in the data folder whose name holds <c>_SWAP</c>, the extension compared exactly, in byte order.</summary>
    public static IEnumerable<string> List(IModlistContext modlist) =>
        modlist.FilesUnder("")
            .Where(p => !p.Contains('/', StringComparison.Ordinal) && p.Contains("_SWAP", StringComparison.Ordinal) && p.EndsWith(".ini", StringComparison.Ordinal) && modlist.IsLoose(p))
            .Order(StringComparer.Ordinal);
}
