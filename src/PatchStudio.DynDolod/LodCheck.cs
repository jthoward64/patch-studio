// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Lod.Helper;
using PatchStudio.Tools;

namespace PatchStudio.DynDolod;

/// <summary>Whether the helper that makes distant detail starts, with EasyLODF4's code in it.</summary>
public static class LodCheck
{
    /// <param name="folder">An empty folder it may write into.</param>
    /// <exception cref="ToolFailedException">It does not.</exception>
    public static void Run(string folder)
    {
        string Folder(string name) => Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
        try
        {
            LodHelper.Run(new([], new Dictionary<string, GivenFile>(), [], Folder("output"), Folder("memory"), null, [], new()), Folder("asked"));
        }
        catch (LodFailedException failed)
        {
            // EasyLODF4 itself says that no world is there to make it for
            if (failed.Failure != LodFailure.Stopped || failed.InnerException is not null)
            {
                throw new ToolFailedException(failed.Message, failed.Said);
            }
        }
    }
}
