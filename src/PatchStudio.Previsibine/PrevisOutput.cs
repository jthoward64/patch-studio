// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Previsibine;

/// <summary>The folder a run's files wait in until it ends. What a run that did not end left there is kept for the next.</summary>
/// <remarks>Files are written and found on many threads at once.</remarks>
public sealed class PrevisOutput : IDisposable
{
    private readonly string _folder;
    private readonly string _files;
    private readonly PrevisBefore _before;
    private readonly FileStream _notes;
    private readonly ConcurrentDictionary<string, bool> _written = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="folder">The folder, of no other use.</param>
    /// <param name="before">What the last run that ended left elsewhere.</param>
    /// <exception cref="IOException">Another run has the folder.</exception>
    public PrevisOutput(string folder, PrevisBefore before)
    {
        (_folder, _files, _before) = (folder, Path.Combine(folder, "files"), before);
        Directory.CreateDirectory(folder);
        _notes = new FileStream(Path.Combine(folder, "notes"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        if (_notes.Length == 0 && Directory.Exists(_files))
        {
            Directory.Delete(_files, recursive: true);
        }
        Directory.CreateDirectory(_files);
        var notes = new byte[_notes.Length];
        _notes.ReadExactly(notes);
        Notes = notes;
    }

    /// <summary>What runs that did not end said of the files they left here.</summary>
    public IReadOnlyList<byte> Notes { get; }

    /// <summary>What the last run that ended said of its files.</summary>
    public IReadOnlyList<byte> State => _before.State;

    /// <summary>Where a file of this run is.</summary>
    internal string Made(string path) => Path.Combine(_files, path.Replace('\\', '/'));

    /// <summary>Where a file an earlier run made is; null for none.</summary>
    internal string? Before(string path) => Made(path) is var left && File.Exists(left) ? left : _before.Find(path);

    internal void Write(string path, ReadOnlySpan<byte> bytes)
    {
        var target = Made(path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        using (var stream = File.Create(target))
        {
            stream.Write(bytes);
        }
        _written[path] = true;
    }

    // never on two threads at once
    internal void Note(ReadOnlySpan<byte> bytes)
    {
        _notes.Write(bytes);
        _notes.Flush();
    }

    /// <summary>Puts the files of a run that ended into a folder, and removes this one.</summary>
    /// <param name="kept">The files of earlier runs that belong to it.</param>
    /// <param name="target">The folder.</param>
    public void Give(IEnumerable<string> kept, string target)
    {
        foreach (var path in kept.Concat(_written.Keys).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var to = Path.Combine(target, path.Replace('\\', '/'));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            if (Made(path) is var made && File.Exists(made))
            {
                File.Move(made, to);
            }
            else
            {
                File.Copy(_before.Find(path) ?? throw new FileNotFoundException($"{path} of an earlier build is gone", path), to);
            }
        }
        _notes.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    public void Dispose() => _notes.Dispose();
}
