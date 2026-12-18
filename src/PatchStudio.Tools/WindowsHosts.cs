// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>Where Windows programs run on this system.</summary>
public static class WindowsHosts
{
    /// <param name="folder">The folder the host keeps between runs.</param>
    public static IWindowsHost For(string folder) => OperatingSystem.IsWindows() ? new NativeWindows(folder) : new WineFlatpak(folder);
}
