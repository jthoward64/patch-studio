// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Lod.Helper;
using PatchStudio.Lod.Skyrim;
using PatchStudio.Tools;

namespace PatchStudio.DynDolod;

/// <summary>Whether the helper that makes distant detail starts, with EasyLODF4's code in it and lodlite's.</summary>
public static class LodCheck
{
    /// <param name="folder">An empty folder it may write into.</param>
    /// <exception cref="ToolFailedException">It does not.</exception>
    public static void Run(string folder)
    {
        string Folder(string name) => Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
        Starts(() => LodHelper.Run(new Fallout4LodRequest([], new Dictionary<string, GivenFile>(), [], Folder("output"), Folder("memory"), null, [], new()), Folder("asked")));
        Starts(() => LodHelper.Run(new SkyrimLodRequest([], [], [], [], "", "", Folder("output"), Folder("memory"), ["None"], new()), Folder("asked")));
    }

    private static void Starts(Action run)
    {
        try
        {
            run();
        }
        catch (LodFailedException failed) when (failed is { Failure: LodFailure.Stopped, InnerException: null } or { Failure: LodFailure.NoGraphics })
        {
            // each itself says that no world is there to make it for, or that nothing here can draw
        }
        catch (LodFailedException failed)
        {
            throw new ToolFailedException(failed.Message, failed.Said);
        }
    }
}
