// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>The folder a layer's files are in, laid out like the data folder: a temporary one until the project is saved, which goes once nothing holds
/// it, then the project's own.</summary>
/// <remarks>Members are safe to call from any thread.</remarks>
public sealed class LayerFolder : ILayerContent
{
    // guards every folder's path and holds
    private static readonly Lock Gate = new();

    private static readonly HashSet<LayerFolder> AllHeld = [];

    // the temporary folder it is in; null once a project's
    private StagingFolder? _staging;
    private string _path;
    private int _holds;
    private int _pins;
    // temporary folders left for another place while pinned
    private readonly List<StagingFolder> _left = [];

    private LayerFolder(string path, StagingFolder? staging) => (_path, _staging) = (path, staging);

    /// <summary>Where files of a project without a folder are kept: <c>$XDG_STATE_HOME/PatchStudio/layers</c> (<c>~/.local/state</c> by default), or the
    /// local application data folder on Windows.</summary>
    public static string DefaultRoot => Path.Combine(Path.GetDirectoryName(Logging.LogFolder.Root)!, "layers");

    /// <summary>A new temporary folder, which goes with the process unless <see cref="Hold"/> is taken and released or it is discarded first.</summary>
    /// <param name="root">The folder it is made in, best on the drive the project is on.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "the folder owns it until released")]
    public static LayerFolder In(string root)
    {
        StagingFolder.Sweep(root);
        var staging = new StagingFolder(root);
        return new LayerFolder(Directory.CreateDirectory(Path.Combine(staging.Path, "files")).FullName, staging);
    }

    /// <summary>A new temporary folder, as <see cref="In"/> makes it, of what another folder on the same drive holds, which is moved there.</summary>
    internal static LayerFolder Of(string moved, string root)
    {
        var folder = In(root);
        Directory.Delete(folder._path);
        if (Directory.Exists(moved))
        {
            Directory.Move(moved, folder._path);
        }
        return folder;
    }

    /// <summary>A folder a project keeps.</summary>
    internal static LayerFolder At(string path) => new(path, null);

    /// <summary>Where it is now.</summary>
    public string Location
    {
        get
        {
            lock (Gate)
            {
                return _path;
            }
        }
    }

    /// <summary>A folder beside a temporary one, on the same drive, which goes with it.</summary>
    public string Beside(string name)
    {
        lock (Gate)
        {
            return Directory.CreateDirectory(Path.Combine((_staging ?? throw new InvalidOperationException("The folder is a project's")).Path, name)).FullName;
        }
    }

    // a save may move the folder between the look and the read
    public Result<T> Read<T>(string path, LayerFile file, Func<string, T> read)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(read);
        while (true)
        {
            var root = Location;
            var real = Path.Combine(root, path);
            try
            {
                if (file.Is(real))
                {
                    return Result.Ok(read(real));
                }
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException && !File.Exists(real))
            {
            }
            if (root == Location)
            {
                return File.Exists(real) ? new LayerFileChanged(path) : new LayerFileGone(path);
            }
        }
    }

    /// <summary>Keeps the folder until disposed; a temporary one goes with its last hold.</summary>
    public IDisposable Hold()
    {
        lock (Gate)
        {
            _holds++;
            AllHeld.Add(this);
        }
        return new Holding(this);
    }

    /// <summary>Keeps the files where they are until disposed, a save copying them rather than moving them.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "what is given disposes the hold")]
    public IPinnedContent Pin()
    {
        lock (Gate)
        {
            _pins++;
            return new Pinned(this, _path, Hold());
        }
    }

    /// <summary>Removes a temporary folder nothing holds.</summary>
    public void Discard() => Drop(0);

    /// <summary>Whether anything holds files in the folder or below it.</summary>
    internal static bool Held(string folder)
    {
        lock (Gate)
        {
            return AllHeld.Any(h => h._path == folder || h._path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal));
        }
    }

    /// <summary>Renames a temporary folder to the target, whose parent exists.</summary>
    /// <returns>False when it is a project's, or cannot be renamed there, such as onto another drive.</returns>
    internal bool MoveTo(string target)
    {
        lock (Gate)
        {
            if (_staging is null || _pins > 0)
            {
                return false;
            }
            try
            {
                Directory.Move(_path, target);
            }
            catch (IOException)
            {
                return false;
            }
            Settle(target);
            return true;
        }
    }

    /// <summary>Makes the target, which holds the same files, where they are.</summary>
    internal void Settle(string target)
    {
        StagingFolder? left;
        lock (Gate)
        {
            (_path, left, _staging) = (target, _staging, null);
            if (_pins > 0 && left is not null)
            {
                _left.Add(left);
                return;
            }
        }
        left?.Dispose();
    }

    private void Drop(int holds)
    {
        StagingFolder? left;
        lock (Gate)
        {
            _holds -= holds;
            if (_holds > 0)
            {
                return;
            }
            AllHeld.Remove(this);
            (left, _staging) = (_staging, null);
        }
        left?.Dispose();
    }

    private void Unpin()
    {
        List<StagingFolder> left = [];
        lock (Gate)
        {
            if (--_pins == 0)
            {
                left.AddRange(_left);
                _left.Clear();
            }
        }
        left.ForEach(f => f.Dispose());
    }

    private sealed class Pinned(LayerFolder folder, string root, IDisposable hold) : IPinnedContent
    {
        private LayerFolder? _folder = folder;

        public string PathOf(string path) => Path.Combine(root, path);

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _folder, null) is { } pinned)
            {
                pinned.Unpin();
                hold.Dispose();
            }
        }
    }

    private sealed class Holding(LayerFolder folder) : IDisposable
    {
        private LayerFolder? _folder = folder;

        public void Dispose() => Interlocked.Exchange(ref _folder, null)?.Drop(1);
    }
}
