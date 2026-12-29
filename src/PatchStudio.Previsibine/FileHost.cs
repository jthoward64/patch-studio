// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using PatchStudio.Tools;

namespace PatchStudio.Previsibine;

/// <summary>Serves a run's file reads and takes the files it makes, on many threads at once.</summary>
/// <param name="open">Opens the game file of a data-relative path; null when there is none.</param>
/// <param name="output">Takes the files made, and has those of earlier runs.</param>
/// <param name="log">Given the path of each file made or kept; null for nowhere.</param>
/// <param name="cancel">Ends the run at the next file it makes.</param>
internal sealed unsafe class FileHost(Func<string, Stream?> open, PrevisOutput output, ToolLog? log, CancellationToken cancel)
{
    private ExceptionDispatchInfo? _failed;

    /// <summary>Rethrows the first exception a read or write threw.</summary>
    public void ThrowIfFailed() => _failed?.Throw();

    public static Native.PvbAssets Assets(GCHandle self) => new() { Ctx = GCHandle.ToIntPtr(self), Read = &ReadGame, Release = &Release };

    public static Native.PvbSink Sink(GCHandle self) => new()
    {
        Ctx = GCHandle.ToIntPtr(self),
        Write = &Write,
        Note = &Note,
        Kept = &Kept,
        Written = new() { Ctx = GCHandle.ToIntPtr(self), Read = &ReadMade, Release = &Release },
    };

    public static Native.PvbAssets Before(GCHandle self) => new() { Ctx = GCHandle.ToIntPtr(self), Read = &ReadBefore, Release = &Release };

    private FileStream Made(string path) => File.OpenRead(output.Made(path));

    private FileStream? Left(string path) => output.Before(path) is { } left ? File.OpenRead(left) : null;

    private Stream? Found(string path) => open(path);

    private void Take(Native.PvbFile file)
    {
        cancel.ThrowIfCancellationRequested();
        var path = file.Path.Text();
        output.Write(path, new ReadOnlySpan<byte>(file.Data, checked((int)file.Len)));
        log?.Add(path);
    }

    private void Take(byte* notes, nuint length) => output.Note(new ReadOnlySpan<byte>(notes, checked((int)length)));

    private void Keep(string path) => log?.Add($"Kept {path}");

    // an exception must not unwind into native code
    [SuppressMessage("Design", "CA1031", Justification = "It is rethrown once the call returns.")]
    private static byte Guarded(nint ctx, Func<FileHost, bool> act, bool always = false)
    {
        var host = (FileHost)GCHandle.FromIntPtr(ctx).Target!;
        try
        {
            return (always || host._failed is null) && act(host) ? (byte)1 : (byte)0;
        }
        catch (Exception e)
        {
            Interlocked.CompareExchange(ref host._failed, ExceptionDispatchInfo.Capture(e), null);
            return 0;
        }
    }

    private static bool Lend(Stream? found, Native.PvbBytes* to)
    {
        if (found is null)
        {
            return false;
        }
        var file = new LentFile(found);
        *to = new Native.PvbBytes { Ptr = file.At, Len = file.Length, Handle = GCHandle.ToIntPtr(GCHandle.Alloc(file)) };
        return true;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte ReadGame(nint ctx, Native.PvbStr path, Native.PvbBytes* to) => Guarded(ctx, h => Lend(h.Found(path.Text()), to));

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte ReadMade(nint ctx, Native.PvbStr path, Native.PvbBytes* to) => Guarded(ctx, h => Lend(h.Made(path.Text()), to));

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte ReadBefore(nint ctx, Native.PvbStr path, Native.PvbBytes* to) => Guarded(ctx, h => Lend(h.Left(path.Text()), to));

    // what notes tell of is already written, so a run that is stopping takes them too
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte Note(nint ctx, byte* notes, nuint length) => Guarded(ctx, h =>
    {
        h.Take(notes, length);
        return true;
    }, always: true);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Kept(nint ctx, Native.PvbStr path) => Guarded(ctx, h =>
    {
        h.Keep(path.Text());
        return true;
    });

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte Write(nint ctx, Native.PvbFile file) => Guarded(ctx, h =>
    {
        h.Take(file);
        return true;
    });

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Release(nint ctx, Native.PvbBytes bytes)
    {
        var handle = GCHandle.FromIntPtr(bytes.Handle);
        ((LentFile)handle.Target!).Dispose();
        handle.Free();
    }
}
