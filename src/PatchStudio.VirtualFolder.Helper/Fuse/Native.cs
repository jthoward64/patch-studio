// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PatchStudio.VirtualFolder.Helper.Fuse;

/// <summary>The calls .NET has none for, most to take an open file another process hands over a socket.</summary>
internal static partial class Native
{
    private const int Unix = 1;
    private const int Stream = 1;
    private const int CloseOnExec = 0x80000;
    private const int Interrupted = 4;
    private const int Duplicate = 0;
    private const int High = 512;

    public static uint User { get; } = geteuid();

    public static uint Group { get; } = getegid();

    /// <summary>Two connected sockets, neither of which programs this one starts are given.</summary>
    public static (int Ours, int Theirs) SocketPair()
    {
        Span<int> pair = stackalloc int[2];
        return socketpair(Unix, Stream | CloseOnExec, 0, pair) == 0 ? (pair[0], pair[1]) : throw Failed();
    }

    /// <summary>The same socket under a number programs this one starts are given: a high one, as Flatpak's helper on the host loses a file it happens to
    /// receive under the very number it is to pass it on as, and it receives them under the lowest free.</summary>
    public static int Inherited(int socket) => fcntl(socket, Duplicate, High) is >= 0 and var copy ? copy : throw Failed();

    public static void Close(int descriptor) => _ = close(descriptor);

    /// <summary>Waits for an open file; null when the other end closes without sending one.</summary>
    public static unsafe SafeFileHandle? ReceiveFile(int socket)
    {
        byte data;
        var part = new Part { Base = &data, Length = 1 };
        // a control message of one descriptor: its length, level and type, then the descriptor, padded
        var control = stackalloc long[3];
        var message = new Message { Parts = &part, PartCount = 1, Control = control, ControlLength = 24 };
        nint got;
        while ((got = recvmsg(socket, ref message, 0x40000000)) < 0)
        {
            if (Marshal.GetLastPInvokeError() != Interrupted)
            {
                throw Failed();
            }
        }
        return got > 0 && message.ControlLength >= 20 ? new SafeFileHandle(((int*)control)[4], ownsHandle: true) : null;
    }

    private static MountException Failed() => new(Marshal.GetLastPInvokeErrorMessage());

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct Part
    {
        public void* Base;
        public nuint Length;
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct Message
    {
        public void* Name;
        public uint NameLength;
        public Part* Parts;
        public nuint PartCount;
        public void* Control;
        public nuint ControlLength;
        public int Flags;
    }

    [LibraryImport("libc", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int socketpair(int domain, int type, int protocol, Span<int> pair);

    [LibraryImport("libc")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial uint geteuid();

    [LibraryImport("libc")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial uint getegid();

    [LibraryImport("libc", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int fcntl(int descriptor, int command, int argument);

    [LibraryImport("libc", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int close(int descriptor);

    [LibraryImport("libc", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial nint recvmsg(int socket, ref Message message, int flags);
}
