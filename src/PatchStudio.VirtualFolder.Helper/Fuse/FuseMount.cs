// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Win32.SafeHandles;

namespace PatchStudio.VirtualFolder.Helper.Fuse;

/// <summary>A folder <c>fusermount3</c> mounted, which needs no rights of ours, and the open device its file system is served over. Should this program die,
/// <c>fusermount3</c> sees the socket between them close and unmounts it.</summary>
internal sealed class FuseMount : IDisposable
{
    private const string Mounter = "fusermount3";

    private readonly string _folder;
    private readonly int _socket;

    private FuseMount(string folder, int socket, SafeFileHandle device) => (_folder, _socket, Device) = (folder, socket, device);

    /// <summary>Where the kernel's requests are read and the answers written.</summary>
    public SafeFileHandle Device { get; }

    /// <exception cref="MountException">It cannot be mounted.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "the mount owns the device and disposes it")]
    public static FuseMount On(string folder)
    {
        var (ours, theirs) = Native.SocketPair();
        var given = Native.Inherited(theirs);
        Native.Close(theirs);
        try
        {
            var start = Command("-o", "fsname=patchstudio,subtype=patchstudio,auto_unmount", "--", folder);
            start.Environment["_FUSE_COMMFD"] = given.ToString(CultureInfo.InvariantCulture);
            // left running: it waits to unmount
            using var mounter = Start(start);
            Native.Close(given);
            given = -1;
            return Native.ReceiveFile(ours) is { } device ? new FuseMount(folder, ours, device)
                : throw new MountException(mounter.StandardError.ReadToEnd().Trim());
        }
        catch
        {
            Native.Close(ours);
            if (given >= 0)
            {
                Native.Close(given);
            }
            throw;
        }
    }

    // takes the folder away at once, also from who still has files in it open
    public void Dispose()
    {
        using (var unmounter = Start(Command("-u", "-z", "--", _folder)))
        {
            unmounter.WaitForExit();
        }
        Device.Dispose();
        Native.Close(_socket);
    }

    private static ProcessStartInfo Command(params string[] arguments) =>
        new(Mounter, arguments) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };

    private static Process Start(ProcessStartInfo start)
    {
        try
        {
            return Process.Start(start)!;
        }
        catch (Win32Exception failed)
        {
            throw new MountException($"{Mounter}: {failed.Message}", failed) { NotInstalled = true };
        }
    }
}
