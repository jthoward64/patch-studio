// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Spid;

/// <summary>The configs SPID reads, in its order (LookupConfigs.cpp:94, CLibUtil distribution.hpp:29-43).</summary>
internal static class SpidFiles
{
    /// <summary>Loose <c>.ini</c> files directly in the data folder whose name holds <c>_DISTR</c>, the extension compared exactly, in byte order.</summary>
    public static IEnumerable<string> List(IModlistContext modlist) =>
        modlist.FilesUnder("")
            .Where(p => !p.Contains('/', StringComparison.Ordinal) && p.Contains("_DISTR", StringComparison.Ordinal) && p.EndsWith(".ini", StringComparison.Ordinal) && modlist.IsLoose(p))
            .Order(StringComparer.Ordinal);
}
