// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Runtime.Versioning;
using Fsp;

namespace PatchStudio.VirtualFolder.Helper.WinFsp;

/// <summary>A folder mounted with WinFsp; it is unmounted when disposed, and by WinFsp when this process ends however it does.</summary>
[SupportedOSPlatform("windows")]
internal sealed class WinFspMount : IDisposable
{
    private readonly FileSystemHost _host;

    private WinFspMount(FileSystemHost host) => _host = host;

    /// <exception cref="MountException">It cannot be mounted.</exception>
    public static WinFspMount On(string folder, Overlay overlay, string copies, SlowRequests slow)
    {
        if (!Directory.Exists(folder))
        {
            throw new MountException($"{folder} is not a folder.");
        }
        if (Directory.EnumerateFileSystemEntries(folder).Any())
        {
            throw new MountException($"{folder} is not empty.");
        }
        FileSystemHost host;
        try
        {
            host = new FileSystemHost(new WinFspServer(overlay, copies, slow));
        }
        catch (TypeInitializationException missing) when (missing.InnerException is DllNotFoundException)
        {
            throw new MountException("WinFsp is not installed.", missing) { NotInstalled = true };
        }
        // WinFsp makes the folder it mounts on, and takes it away once unmounted
        Directory.Delete(folder);
        var status = host.Mount(folder);
        if (status < 0)
        {
            host.Dispose();
            Directory.CreateDirectory(folder);
            throw new MountException($"{folder}: {new Win32Exception((int)FileSystemBase.Win32FromNtStatus(status)).Message}");
        }
        return new WinFspMount(host);
    }

    public void Dispose()
    {
        _host.Unmount();
        _host.Dispose();
    }
}
