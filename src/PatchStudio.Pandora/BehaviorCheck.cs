// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.Pandora;

/// <summary>Whether the helper that runs Pandora starts, and Pandora in it.</summary>
public static class BehaviorCheck
{
    /// <param name="folder">An empty folder to run in.</param>
    /// <exception cref="ToolFailedException">It does not.</exception>
    public static void Run(string folder)
    {
        var (data, output, list) = (Path.Combine(folder, "data"), Path.Combine(folder, "output"), Path.Combine(folder, "patches"));
        Directory.CreateDirectory(data);
        Directory.CreateDirectory(output);
        File.WriteAllText(list, "");
        var (exit, printed) = ToolProcess.Run(BehaviorPatcher.Command([data, output, list, Path.Combine(folder, "problems")], folder));
        if (exit != 0)
        {
            throw new ToolFailedException(printed, printed);
        }
    }
}
