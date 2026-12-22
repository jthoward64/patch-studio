// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace PatchStudio.VirtualFolder.Helper.Fuse;

/// <summary>Answers the kernel's requests for a mounted folder out of a virtual one.</summary>
/// <param name="overlay">The virtual folder.</param>
/// <param name="copies">Where what is written goes, whose free space the folder has.</param>
/// <param name="device">The mount's device.</param>
/// <param name="slow">Times each request.</param>
internal sealed class FuseServer(Overlay overlay, string copies, SafeFileHandle device, SlowRequests slow)
{
    private const int Threads = 8;
    private const int Transfer = 1 << 20;
    private const int PageSize = 4096;
    private const uint Major = 7;
    private const uint Minor = 44;
    // the notice that every name the kernel remembers is out of date, which it knows from this minor version on
    private const int NamesChanged = 8;
    private const uint NamesChangedSince = 44;
    private const uint AsyncRead = 1 << 0;
    private const uint TruncateOnOpen = 1 << 3;
    private const uint BigWrites = 1 << 5;
    private const uint FolderPlus = 1 << 13;
    private const uint FolderPlusAuto = 1 << 14;
    private const uint ParallelFolders = 1 << 18;
    private const uint MaxPages = 1 << 22;
    private const uint KeepCache = 1 << 1;
    private const uint Exclusive = 0x80;
    private const uint Truncate = 0x200;
    private const uint NoReplace = 1;
    private const uint FolderMode = 0x4000 | 0x1ED;
    private const uint FileMode = 0x8000 | 0x1ED;
    private const uint FolderType = 4;
    private const uint FileType = 8;
    private const ulong Remembered = 3600;
    // Wine takes a folder with this name in it for one that finds names in any case, and does not list it to look for another spelling
    private const string AnyCase = ".ciopfs";
    private const ulong AnyCaseNode = ulong.MaxValue - 1;

    private readonly Nodes _nodes = new(overlay.Root);
    private readonly Spellings _spellings = new();
    private readonly ConcurrentDictionary<ulong, OpenFile> _files = new();
    private readonly ConcurrentDictionary<ulong, IReadOnlyList<Entry>> _listings = new();
    private readonly DateTime _started = DateTime.UtcNow;
    private readonly TaskCompletionSource _initialized = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly DriveInfo _disk = new(Path.GetFullPath(copies));
    private ulong _lastHandle;
    // how long the kernel may go by a name it looked up: not at all when it cannot be told of a change made under another spelling
    private ulong _nameSeconds;

    /// <summary>Starts answering, until the folder is unmounted, and returns once the system's first request is answered.</summary>
    public void Start()
    {
        for (var i = 0; i < Threads; i++)
        {
            new Thread(Serve) { IsBackground = true, Name = "FUSE" }.Start();
        }
        _initialized.Task.Wait();
    }

    private void Serve()
    {
        var request = GC.AllocateUninitializedArray<byte>(Transfer + PageSize, pinned: true);
        var answer = GC.AllocateUninitializedArray<byte>(Transfer + PageSize, pinned: true);
        var head = Unsafe.SizeOf<RequestHeader>();
        while (Next(request) is { } length)
        {
            var header = MemoryMarshal.Read<RequestHeader>(request);
            if (header.Operation is Operation.Forget or Operation.ForgetMany or Operation.Interrupt)
            {
                continue;
            }
            var body = new Answering(answer.AsSpan(Unsafe.SizeOf<AnswerHeader>()));
            int error;
            using (slow.Begin(header.Operation.ToString(), _nodes[header.Node]))
            {
                error = Handle(header, request.AsSpan(head, length - head), ref body);
            }
            Send(answer, -error, header.Unique, error == 0 ? body.Length : 0);
            if (header.Operation == Operation.Initialize)
            {
                _initialized.TrySetResult();
            }
        }
    }

    // the next request's length; null once the folder is unmounted
    private int? Next(byte[] request)
    {
        while (true)
        {
            try
            {
                return RandomAccess.Read(device, request, 0);
            }
            catch (IOException failed) when (Errno.Of(failed) is Errno.NoEntry or Errno.Interrupted or Errno.TryAgain)
            {
                // the request was withdrawn, or the wait interrupted
            }
            catch (IOException)
            {
                return null;
            }
        }
    }

    // error: the system's number for it, negative; a notice's own number, with no request it answers
    private void Send(byte[] answer, int error, ulong unique, int length)
    {
        var total = Unsafe.SizeOf<AnswerHeader>() + length;
        MemoryMarshal.Write(answer, new AnswerHeader((uint)total, error, unique));
        try
        {
            RandomAccess.Write(device, answer.AsSpan(0, total), 0);
        }
        catch (IOException failed) when (Errno.Of(failed) is Errno.NoEntry or Errno.NoDevice)
        {
            // who asked is gone, or the folder is
        }
        catch (IOException failed)
        {
            Console.Error.WriteLine($"An answer of {total} bytes was not taken: {failed.Message}");
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1031", Justification = "a request without an answer hangs the program that made it")]
    private int Handle(RequestHeader header, ReadOnlySpan<byte> request, ref Answering answer)
    {
        try
        {
            return header.Operation switch
            {
                Operation.Initialize => Initialize(request, ref answer),
                Operation.Destroy or Operation.Synchronize or Operation.SynchronizeFolder => 0,
                Operation.Statistics => Statistics(ref answer),
                Operation.Read => Read(MemoryMarshal.Read<TransferRequest>(request), ref answer),
                Operation.Write => Write(request, ref answer),
                Operation.Release => Release(MemoryMarshal.Read<ulong>(request)),
                Operation.ReadFolder or Operation.ReadFolderPlus =>
                    List(header.Node, MemoryMarshal.Read<TransferRequest>(request), header.Operation == Operation.ReadFolderPlus, ref answer),
                Operation.ReleaseFolder => _listings.TryRemove(MemoryMarshal.Read<ulong>(request), out _) ? 0 : Errno.BadDescriptor,
                // what .NET and others move files with first, then falling back
                Operation.HardLink or Operation.MakeLink => Errno.NotPermitted,
                _ => _nodes[header.Node] is { } entry ? Handle(header, entry, request, ref answer) : Errno.NoEntry,
            };
        }
        catch (Exception failed)
        {
            if (failed is not (IOException or UnauthorizedAccessException))
            {
                Console.Error.WriteLine($"{header.Operation}: {failed}");
            }
            return Errno.Of(failed);
        }
    }

    private int Handle(RequestHeader header, Entry entry, ReadOnlySpan<byte> request, ref Answering answer) => header.Operation switch
    {
        Operation.Lookup => Lookup(header.Node, entry, Name(ref request), ref answer),
        Operation.GetAttributes => GetAttributes(header.Node, entry, ref answer),
        Operation.SetAttributes => SetAttributes(header.Node, entry, MemoryMarshal.Read<SetAttributesRequest>(request), ref answer),
        Operation.Open => Open(entry, MemoryMarshal.Read<OpenRequest>(request).Flags, ref answer),
        Operation.OpenFolder => OpenFolder(entry, ref answer),
        Operation.Create => Create(header.Node, entry, request, ref answer),
        Operation.MakeNode => Make(header.Node, entry, request[Unsafe.SizeOf<CreateRequest>()..], isFolder: false, ref answer),
        Operation.MakeFolder => Make(header.Node, entry, request[Unsafe.SizeOf<MakeFolderRequest>()..], isFolder: true, ref answer),
        Operation.Unlink => Delete(header.Node, entry, Name(ref request), isFolder: false),
        Operation.RemoveFolder => Delete(header.Node, entry, Name(ref request), isFolder: true),
        Operation.Rename => Rename(header.Node, entry, MemoryMarshal.Read<RenameRequest>(request).Folder, 0, request[Unsafe.SizeOf<RenameRequest>()..]),
        Operation.RenameWithFlags => Rename(
            header.Node, entry, MemoryMarshal.Read<RenameWithFlagsRequest>(request).Folder, MemoryMarshal.Read<RenameWithFlagsRequest>(request).Flags,
            request[Unsafe.SizeOf<RenameWithFlagsRequest>()..]),
        _ => Errno.NotImplemented,
    };

    private int Initialize(ReadOnlySpan<byte> request, ref Answering answer)
    {
        var kernel = MemoryMarshal.Read<InitializeRequest>(request);
        _nameSeconds = kernel.Minor >= NamesChangedSince ? Remembered : 0;
        answer.Add(new InitializeAnswer(
            Major, Math.Min(Minor, kernel.Minor), kernel.ReadAhead,
            kernel.Flags & (AsyncRead | TruncateOnOpen | BigWrites | FolderPlus | FolderPlusAuto | ParallelFolders | MaxPages),
            64, 48, Transfer, 1, Transfer / PageSize, 0, 0, 0, 0, 0, 0));
        return 0;
    }

    private int Statistics(ref Answering answer)
    {
        var (total, free) = ((ulong)(_disk.TotalSize / PageSize), (ulong)(_disk.AvailableFreeSpace / PageSize));
        answer.Add(new StatisticsAnswer(total, free, free, 0, 0, PageSize, 255, PageSize, 0, 0, 0, 0));
        return 0;
    }

    private int Lookup(ulong folder, Entry entry, string name, ref Answering answer)
    {
        if (name == AnyCase)
        {
            answer.Add(new EntryAnswer(
                AnyCaseNode, 0, Remembered, Remembered, 0, 0, new Attributes(AnyCaseNode, 0, 0, 0, 0, 0, 0, 0, 0, FileMode, 1, Native.User, Native.Group, 0, PageSize, 0)));
            return 0;
        }
        Told(entry, folder, name);
        if (overlay.LookUp(entry, name) is not { } found)
        {
            // no node: the kernel may go by the name not being there
            answer.Add(new EntryAnswer(0, 0, _nameSeconds, 0, 0, 0, default));
            return 0;
        }
        return Answer(folder, name, found, ref answer);
    }

    private int Answer(ulong folder, string name, Entry entry, ref Answering answer)
    {
        var node = _nodes.Of(folder, name, entry);
        if (AttributesOf(node, entry) is not { } attributes)
        {
            return Errno.NoEntry;
        }
        answer.Add(new EntryAnswer(node, 0, _nameSeconds, Remembered, 0, 0, attributes));
        return 0;
    }

    private int GetAttributes(ulong node, Entry entry, ref Answering answer)
    {
        if (AttributesOf(node, entry) is not { } attributes)
        {
            return Errno.NoEntry;
        }
        answer.Add(new AttributesAnswer(Remembered, 0, 0, attributes));
        return 0;
    }

    private Attributes? AttributesOf(ulong node, Entry entry)
    {
        if (entry.IsFolder)
        {
            var (seconds, rest) = Unix(_started);
            return new Attributes(node, 0, 0, seconds, seconds, seconds, rest, rest, rest, FolderMode, 2, Native.User, Native.Group, 0, PageSize, 0);
        }
        if (entry.Stamp() is not var (size, written))
        {
            return null;
        }
        var (at, nanoseconds) = Unix(written);
        return new Attributes(
            node, (ulong)size, (ulong)((size + 511) / 512), at, at, at, nanoseconds, nanoseconds, nanoseconds, FileMode, 1, Native.User, Native.Group, 0,
            PageSize, 0);
    }

    private int SetAttributes(ulong node, Entry entry, SetAttributesRequest request, ref Answering answer)
    {
        if (!entry.IsFolder)
        {
            if (request.Valid.HasFlag(SetFields.Size))
            {
                if (request.Valid.HasFlag(SetFields.Handle) && _files.TryGetValue(request.Handle, out var open))
                {
                    open.SetLength((long)request.Size);
                }
                else
                {
                    using var file = overlay.Open(entry);
                    file.SetLength((long)request.Size);
                }
            }
            if (request.Valid.HasFlag(SetFields.WrittenNow))
            {
                entry.SetWritten(DateTime.UtcNow);
            }
            else if (request.Valid.HasFlag(SetFields.Written))
            {
                entry.SetWritten(DateTime.UnixEpoch.AddSeconds((long)request.Written).AddTicks(request.WrittenNanoseconds / 100));
            }
        }
        return GetAttributes(node, entry, ref answer);
    }

    private int Open(Entry entry, uint flags, ref Answering answer)
    {
        if (entry.IsFolder)
        {
            return Errno.IsAFolder;
        }
        var file = overlay.Open(entry);
        if ((flags & Truncate) != 0)
        {
            file.SetLength(0);
        }
        answer.Add(new OpenAnswer(Hold(_files, file), KeepCache, 0));
        return 0;
    }

    private int OpenFolder(Entry entry, ref Answering answer)
    {
        if (!entry.IsFolder)
        {
            return Errno.NotAFolder;
        }
        answer.Add(new OpenAnswer(Hold(_listings, overlay.List(entry)), 0, 0));
        return 0;
    }

    private ulong Hold<T>(ConcurrentDictionary<ulong, T> held, T value)
    {
        var handle = Interlocked.Increment(ref _lastHandle);
        held[handle] = value;
        return handle;
    }

    private int Release(ulong handle)
    {
        if (!_files.TryRemove(handle, out var file))
        {
            return Errno.BadDescriptor;
        }
        file.Dispose();
        return 0;
    }

    private int Read(TransferRequest request, ref Answering answer)
    {
        if (!_files.TryGetValue(request.Handle, out var file))
        {
            return Errno.BadDescriptor;
        }
        answer.Length += file.Read(answer.Rest[..(int)Math.Min(request.Size, Transfer)], (long)request.Offset);
        return 0;
    }

    private int Write(ReadOnlySpan<byte> request, ref Answering answer)
    {
        var to = MemoryMarshal.Read<TransferRequest>(request);
        if (!_files.TryGetValue(to.Handle, out var file))
        {
            return Errno.BadDescriptor;
        }
        file.Write(request.Slice(Unsafe.SizeOf<TransferRequest>(), (int)to.Size), (long)to.Offset);
        answer.Add(new WriteAnswer(to.Size, 0));
        return 0;
    }

    private int Create(ulong folder, Entry entry, ReadOnlySpan<byte> request, ref Answering answer)
    {
        var flags = MemoryMarshal.Read<CreateRequest>(request).Flags;
        request = request[Unsafe.SizeOf<CreateRequest>()..];
        var name = Name(ref request);
        Told(entry, folder, name);
        var outcome = overlay.CreateFile(entry, name, out var file);
        if (outcome == Outcome.Exists && (flags & Exclusive) == 0)
        {
            file = overlay.Find(entry, name);
        }
        else if (outcome != Outcome.Done)
        {
            return Errno.Of(outcome);
        }
        else
        {
            ChangedUnder(entry, folder, name);
        }
        if (file is null)
        {
            return Errno.NoEntry;
        }
        return Answer(folder, name, file, ref answer) is not 0 and var failed ? failed : Open(file, flags, ref answer);
    }

    private int Make(ulong folder, Entry entry, ReadOnlySpan<byte> request, bool isFolder, ref Answering answer)
    {
        var name = Name(ref request);
        Told(entry, folder, name);
        var error = Changed(isFolder ? overlay.CreateFolder(entry, name, out var made) : overlay.CreateFile(entry, name, out made), entry, folder, name);
        return error != 0 ? error : Answer(folder, name, made!, ref answer);
    }

    private int Delete(ulong folder, Entry entry, string name, bool isFolder)
    {
        Told(entry, folder, name);
        return Changed(isFolder ? overlay.DeleteFolder(entry, name) : overlay.DeleteFile(entry, name), entry, folder, name);
    }

    private int Rename(ulong folder, Entry entry, ulong to, uint flags, ReadOnlySpan<byte> names)
    {
        if ((flags & ~NoReplace) != 0)
        {
            return Errno.Invalid;
        }
        if (_nodes[to] is not { } target)
        {
            return Errno.NoEntry;
        }
        var (name, newName) = (Name(ref names), Name(ref names));
        Told(entry, folder, name);
        Told(target, to, newName);
        var outcome = overlay.Rename(entry, name, target, newName, replace: (flags & NoReplace) == 0);
        if (outcome == Outcome.Done)
        {
            if (_spellings.Changed(entry, folder, name) | _spellings.Changed(target, to, newName))
            {
                TellNamesChanged();
            }
            _nodes.Moved(folder, name, to, newName);
        }
        return Errno.Of(outcome);
    }

    private int Changed(Outcome outcome, Entry folder, ulong node, string name)
    {
        if (outcome == Outcome.Done)
        {
            ChangedUnder(folder, node, name);
        }
        return Errno.Of(outcome);
    }

    private void ChangedUnder(Entry folder, ulong node, string name)
    {
        if (_spellings.Changed(folder, node, name))
        {
            TellNamesChanged();
        }
    }

    private void Told(Entry folder, ulong node, string name)
    {
        if (_nameSeconds > 0)
        {
            _spellings.Told(folder, node, name);
        }
    }

    // sent before the change is answered, so whoever made it finds the new names under every spelling
    private void TellNamesChanged()
    {
        if (_nameSeconds > 0)
        {
            _spellings.Forget();
            Send(new byte[Unsafe.SizeOf<AnswerHeader>()], NamesChanged, 0, 0);
        }
    }

    private int List(ulong folder, TransferRequest request, bool plus, ref Answering answer)
    {
        if (!_listings.TryGetValue(request.Handle, out var entries))
        {
            return Errno.BadDescriptor;
        }
        var listed = _nodes[folder];
        var changes = _spellings.Changes;
        if (request.Offset == 0 && listed is not null)
        {
            _listings[request.Handle] = entries = overlay.List(listed);
        }
        var size = (int)Math.Min(request.Size, Transfer);
        for (var i = (int)request.Offset; i < entries.Count; i++)
        {
            var (child, name) = (entries[i], entries[i].Name);
            var bytes = Encoding.UTF8.GetByteCount(name);
            var padded = (Unsafe.SizeOf<FolderEntry>() + bytes + 7) & ~7;
            if (answer.Length + padded + (plus ? Unsafe.SizeOf<EntryAnswer>() : 0) > size)
            {
                break;
            }
            var node = _nodes.Of(folder, name, child);
            if (plus)
            {
                if (listed is not null)
                {
                    Told(listed, folder, name);
                }
                // with no node the kernel takes only the name, and asks for the rest when needed
                answer.Add(AttributesOf(node, child) is { } attributes ? new EntryAnswer(node, 0, _nameSeconds, Remembered, 0, 0, attributes) : default);
            }
            answer.Rest[..padded].Clear();
            Encoding.UTF8.GetBytes(name, answer.Rest[Unsafe.SizeOf<FolderEntry>()..]);
            MemoryMarshal.Write(answer.Rest, new FolderEntry(node, (ulong)i + 1, (uint)bytes, child.IsFolder ? FolderType : FileType));
            answer.Length += padded;
        }
        // a change made while the listing was read may have found none of its names noted
        if (plus && request.Offset == 0 && _spellings.Changes != changes)
        {
            TellNamesChanged();
        }
        return 0;
    }

    private static (ulong Seconds, uint Nanoseconds) Unix(DateTime time)
    {
        var (seconds, rest) = Math.DivRem((time - DateTime.UnixEpoch).Ticks, TimeSpan.TicksPerSecond);
        return rest < 0 ? ((ulong)(seconds - 1), (uint)((rest + TimeSpan.TicksPerSecond) * 100)) : ((ulong)seconds, (uint)(rest * 100));
    }

    // takes the name the request starts with, which ends with a zero byte, off it
    private static string Name(ref ReadOnlySpan<byte> request)
    {
        var end = request.IndexOf((byte)0);
        var name = Encoding.UTF8.GetString(request[..end]);
        request = request[(end + 1)..];
        return name;
    }

    /// <summary>An answer being put together.</summary>
    private ref struct Answering(Span<byte> buffer)
    {
        private Span<byte> Buffer { get; } = buffer;

        public int Length { get; set; }

        public readonly Span<byte> Rest => Buffer[Length..];

        public void Add<T>(T part)
            where T : unmanaged
        {
            MemoryMarshal.Write(Rest, part);
            Length += Unsafe.SizeOf<T>();
        }
    }
}
