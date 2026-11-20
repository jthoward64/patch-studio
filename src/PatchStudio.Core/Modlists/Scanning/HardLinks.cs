// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using System.Text;

namespace PatchStudio.Core.Modlists.Scanning;

/// <summary>How many directory entries name a file.</summary>
internal static class HardLinks
{
    private const int CurrentDirectory = -100;
    private const int NoFollow = 0x100;
    private const uint LinkCountField = 0x4;

    // struct statx is 256 bytes on every architecture; stx_mask at 0, stx_nlink at 16
    private const int StatxSize = 256;
    private const int LinkCountOffset = 16;

    /// <returns>1 off Linux, or when the count cannot be read.</returns>
    public static uint Count(string path)
    {
        if (!OperatingSystem.IsLinux())
        {
            return 1;
        }
        var buffer = new byte[StatxSize];
        return Statx(CurrentDirectory, Encoding.UTF8.GetBytes(path + '\0'), NoFollow, LinkCountField, buffer) == 0
            && (MemoryMarshal.Read<uint>(buffer) & LinkCountField) != 0
                ? MemoryMarshal.Read<uint>(buffer.AsSpan(LinkCountOffset))
                : 1;
    }

    [DllImport("libc", EntryPoint = "statx")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int Statx(int directory, byte[] path, int flags, uint mask, [Out] byte[] buffer);
}
