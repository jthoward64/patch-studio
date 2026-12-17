// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>What an export writes, by path in the data folder ignoring case and slash direction: what its writers wrote, in memory, and the files layers
/// hold, left on disk; one written later stands in place of an earlier.</summary>
public sealed class OutputFiles : IWrittenFiles
{
    private readonly MemoryFiles _written = new();
    private readonly Dictionary<string, (string Path, LayerFiles From)> _held = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Every file's path, with forward slashes.</summary>
    public IReadOnlyList<string> Paths => [.. _written.Files.Keys, .. _held.Values.Select(h => h.Path)];

    public void Write(string path, byte[] content)
    {
        _written.Write(path, content);
        _held.Remove(Key(path));
    }

    /// <summary>Puts every file of a layer among them.</summary>
    /// <returns>The files' paths.</returns>
    public IEnumerable<string> Add(LayerFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);
        foreach (var path in files.List.Keys)
        {
            _written.Remove(path);
            _held[path] = (path, files);
        }
        return files.List.Keys;
    }

    /// <summary>What a layer lists of the file; null for one a writer wrote, or none.</summary>
    public LayerFile? Held(string path) => _held.TryGetValue(Key(path), out var held) ? held.From.List[held.Path] : null;

    /// <summary>Whether the file is a built one, already in the folder.</summary>
    internal bool IsBuiltIn(string path, string folder) => _held.TryGetValue(Key(path), out var held) && held.From.Content is BuiltContent built && built.IsIn(folder);

    /// <exception cref="FileNotFoundException">Nothing was written at the path.</exception>
    public long Size(string path) => Held(path)?.Size ?? Content(path).LongLength;

    /// <summary>Opens the file to read it.</summary>
    /// <exception cref="FileNotFoundException">Nothing was written at the path.</exception>
    /// <returns>As <see cref="LayerFiles.Open"/> for a layer's file.</returns>
    public Result<Stream> Open(string path) =>
        _held.TryGetValue(Key(path), out var held) ? held.From.Open(held.Path) : Result.Ok<Stream>(new MemoryStream(Content(path), writable: false));

    /// <summary>Writes the file over the target, a layer's file with its time.</summary>
    /// <returns>As <see cref="LayerFiles.CopyTo"/> for a layer's file; null once written.</returns>
    /// <exception cref="FileNotFoundException">Nothing was written at the path.</exception>
    public Problem? CopyTo(string path, string target)
    {
        if (_held.TryGetValue(Key(path), out var held))
        {
            return held.From.CopyTo(held.Path, target);
        }
        File.WriteAllBytes(target, Content(path));
        return null;
    }

    private byte[] Content(string path) => _written.Read(path) ?? throw new FileNotFoundException("A writer reported the file written but did not write it", path);

    private static string Key(string path) => path.Replace('\\', '/');
}
