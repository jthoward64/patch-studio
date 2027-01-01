// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

public sealed class TempTree : IDisposable
{
    public TempTree() => Root = Directory.CreateTempSubdirectory("patchstudio-").FullName;

    public string Root { get; }

    /// <summary>Tells paths apart as the host's file system does.</summary>
    public static StringComparer PathComparer => OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    public string Path(string relative) => System.IO.Path.Combine(Root, relative.Replace('/', System.IO.Path.DirectorySeparatorChar));

    public string File(string relative, string contents = "")
    {
        var path = Path(relative);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        Write(() => System.IO.File.WriteAllText(path, contents));
        return path;
    }

    public string File(string relative, byte[] contents)
    {
        var path = Path(relative);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        Write(() => System.IO.File.WriteAllBytes(path, contents));
        return path;
    }

    /// <summary>Writes a file, again for a while on Windows where it cannot be written as long as what is tested reads it.</summary>
    public static void Write(Action write)
    {
        for (var tries = 0; ; tries++)
        {
            try
            {
                write();
                return;
            }
            catch (IOException) when (OperatingSystem.IsWindows() && tries < 200)
            {
                Thread.Sleep(50);
            }
        }
    }

    public string Dir(string relative) => Directory.CreateDirectory(Path(relative)).FullName;

    public string[] Lines(string relative) => System.IO.File.ReadAllLines(Path(relative));

    public void Dispose()
    {
        for (var tries = 0; ; tries++)
        {
            try
            {
                Directory.Delete(Root, recursive: true);
                return;
            }
            // a closed project removes its own folders in it off the UI thread; Windows keeps a file that is open or loaded, as an unloaded patcher's is
            // until it is collected; what is still held is left behind
            catch (Exception e) when (e is DirectoryNotFoundException || (OperatingSystem.IsWindows() && e is IOException or UnauthorizedAccessException))
            {
                if (tries == 5)
                {
                    return;
                }
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Thread.Sleep(50);
            }
        }
    }
}
