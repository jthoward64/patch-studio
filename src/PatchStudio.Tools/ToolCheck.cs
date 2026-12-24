// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.VirtualFolder;

namespace PatchStudio.Tools;

/// <summary>Whether what tools are run with starts.</summary>
public static class ToolCheck
{
    /// <summary>Mounts a file, and reads it there.</summary>
    /// <param name="folder">An empty folder to run in, which programs outside a sandbox see too.</param>
    /// <exception cref="MountException">It cannot be mounted.</exception>
    /// <exception cref="IOException">It cannot be read.</exception>
    public static void Mount(string folder)
    {
        var (behind, copies) = (Path.Combine(folder, "behind.txt"), Path.Combine(folder, "copies"));
        File.WriteAllText(behind, "shown");
        Directory.CreateDirectory(copies);
        using var mounted = ModlistFolder.Mount([("shown.txt", new FolderFile(behind))], folder, copies);
        if (File.ReadAllText(Path.Combine(mounted.Folder, "shown.txt")) != "shown")
        {
            throw new IOException("The mounted file reads differently.");
        }
    }

    /// <summary>Has the program that runs Windows tools run one; elsewhere, where it takes Wine, only looks that it is there.</summary>
    /// <exception cref="ToolFailedException">It does not.</exception>
    public static void Windows()
    {
        var helper = Path.Combine(AppContext.BaseDirectory, WindowedProgram.Helper);
        if (!OperatingSystem.IsWindows())
        {
            if (!File.Exists(helper))
            {
                throw new ToolFailedException($"{helper} is missing");
            }
            return;
        }
        var (exit, printed) = ToolProcess.Run(new ToolCommand(helper, ["--run", Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c", "exit 7"], AppContext.BaseDirectory));
        if (exit != 7)
        {
            throw new ToolFailedException(printed, printed);
        }
    }
}
