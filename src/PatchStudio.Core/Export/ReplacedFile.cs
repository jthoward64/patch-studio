// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Export;

/// <summary>A file written under a temporary name beside its target, then renamed over it, so the target never holds part of it.</summary>
internal static class ReplacedFile
{
    /// <param name="target">The file; its folder must exist.</param>
    /// <param name="write">Writes the file at the path it is given, or says why it cannot, which leaves the target as it was.</param>
    /// <returns>What <paramref name="write"/> gave.</returns>
    public static Problem? Write(string target, Func<string, Problem?> write)
    {
        var temporary = ExportedMods.Partial(target);
        try
        {
            var problem = write(temporary);
            if (problem is null)
            {
                File.Move(temporary, target, overwrite: true);
            }
            else
            {
                File.Delete(temporary);
            }
            return problem;
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }
}
