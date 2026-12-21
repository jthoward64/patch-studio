// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace PatchStudio.Previsibine;

/// <summary>Serves a run's file reads from the managed side, on many threads at once.</summary>
/// <param name="read">A file by data-relative path; null when there is none.</param>
internal sealed unsafe class FileHost(Func<string, byte[]?> read)
{
    private readonly Func<string, byte[]?> _read = read;
    private ExceptionDispatchInfo? _failed;

    /// <summary>Rethrows the first exception a read threw.</summary>
    public void ThrowIfFailed() => _failed?.Throw();

    public static Native.PvbAssets Assets(GCHandle self) => new() { Ctx = GCHandle.ToIntPtr(self), Read = &Read, Release = &Release };

    [SuppressMessage("Design", "CA1031", Justification = "An exception must not unwind into native code; it is rethrown once the call returns.")]
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte Read(nint ctx, Native.PvbStr path, Native.PvbBytes* found)
    {
        var host = (FileHost)GCHandle.FromIntPtr(ctx).Target!;
        try
        {
            if (host._failed is not null || host._read(path.Text()) is not { } bytes)
            {
                return 0;
            }
            var pinned = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            *found = new Native.PvbBytes { Ptr = (byte*)pinned.AddrOfPinnedObject(), Len = (nuint)bytes.Length, Handle = GCHandle.ToIntPtr(pinned) };
            return 1;
        }
        catch (Exception e)
        {
            Interlocked.CompareExchange(ref host._failed, ExceptionDispatchInfo.Capture(e), null);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Release(nint ctx, Native.PvbBytes bytes) => GCHandle.FromIntPtr(bytes.Handle).Free();
}
