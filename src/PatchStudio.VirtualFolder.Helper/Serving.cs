// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.VirtualFolder.Helper.Fuse;
using PatchStudio.VirtualFolder.Helper.WinFsp;

namespace PatchStudio.VirtualFolder.Helper;

/// <summary>Mounts a virtual folder the way the system does.</summary>
internal static class Serving
{
    /// <summary>Mounts it on a folder and answers for it until disposed.</summary>
    /// <param name="folder">The empty folder to mount on.</param>
    /// <param name="overlay">The virtual folder.</param>
    /// <param name="copies">Where what is written goes.</param>
    /// <param name="slow">Times each request.</param>
    /// <exception cref="MountException">It cannot be mounted.</exception>
    public static IDisposable Start(string folder, Overlay overlay, string copies, SlowRequests slow)
    {
        if (OperatingSystem.IsWindows())
        {
            return WinFspMount.On(folder, overlay, copies, slow);
        }
        if (!OperatingSystem.IsLinux())
        {
            throw new MountException("Folders are only mounted on Linux and Windows.");
        }
        var mount = FuseMount.On(folder);
        new FuseServer(overlay, copies, mount.Device, slow).Start();
        return mount;
    }
}
