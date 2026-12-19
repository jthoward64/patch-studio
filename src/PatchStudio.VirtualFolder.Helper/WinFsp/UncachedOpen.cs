// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PatchStudio.VirtualFolder.Helper.WinFsp;

/// <summary>Keeps the handle a Create or Open answers out of the system's cache, so what is written through it reaches the folder as it is
/// written.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class UncachedOpen
{
    private const uint WriteData = 0x2, AppendData = 0x4;

    // FSP_FSCTL_TRANSACT_RSP.Rsp.Create.Opened's flags, whose lowest bit is DisableCache
    private const int OpenedFlags = 124;

    private static readonly string[] Modules = ["winfsp-x64.dll", "winfsp-a64.dll", "winfsp-x86.dll"];

    private static readonly delegate* unmanaged[Cdecl]<nint*> Context = Resolve();

    /// <summary>Whether a handle granted these rights can write.</summary>
    public static bool Writes(uint granted) => (granted & (WriteData | AppendData)) != 0;

    /// <summary>Marks the handle being answered; only while WinFsp waits on a Create or Open.</summary>
    public static void Mark()
    {
        var flags = (uint*)((byte*)Context()[1] + OpenedFlags);
        *flags |= 1;
    }

    // the one the WinFsp wrapper loaded
    private static delegate* unmanaged[Cdecl]<nint*> Resolve()
    {
        var module = Modules.Select(GetModuleHandleW).First(m => m != 0);
        return (delegate* unmanaged[Cdecl]<nint*>)NativeLibrary.GetExport(module, "FspFileSystemGetOperationContext");
    }

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint GetModuleHandleW(string name);
}
