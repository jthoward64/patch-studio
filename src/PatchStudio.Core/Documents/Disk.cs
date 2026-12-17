// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PatchStudio.Core.Documents;

/// <summary>Makes files last through a power cut.</summary>
internal static class Disk
{
    /// <summary>Returns once the files, all on one drive, and what was renamed or removed on it are written out.</summary>
    public static void Flush(IEnumerable<string> files)
    {
        foreach (var file in files)
        {
            // thousands of files flushed one by one take minutes; one stands for its whole drive
            if (OperatingSystem.IsLinux())
            {
                using var any = File.OpenHandle(file);
                if (SyncFileSystem(any) == 0)
                {
                    return;
                }
            }
            using var handle = File.OpenHandle(file, FileMode.Open, FileAccess.ReadWrite);
            RandomAccess.FlushToDisk(handle);
        }
    }

    [DllImport("libc", EntryPoint = "syncfs", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int SyncFileSystem(SafeFileHandle file);
}
