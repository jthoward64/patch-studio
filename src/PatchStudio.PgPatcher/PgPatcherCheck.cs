// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.PgPatcher;

/// <summary>Whether the PGPatcher built with PatchStudio starts.</summary>
public static class PgPatcherCheck
{
    /// <exception cref="ToolFailedException">It does not.</exception>
    public static void Run()
    {
        var (exit, printed) = ToolProcess.Run(new ToolCommand(PgPatcherProgram.Shipped.Path, ["--help"], PgPatcherProgram.Shipped.Folder));
        if (exit != 0)
        {
            throw new ToolFailedException(printed, printed);
        }
    }
}
