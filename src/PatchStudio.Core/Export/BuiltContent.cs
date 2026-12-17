// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>Built files where they are, in the exported mod, which holds the only copy.</summary>
/// <param name="folder">The mod's folder.</param>
internal sealed class BuiltContent(string folder) : ILayerContent, IPinnedContent
{
    /// <summary>Whether the files are in this folder.</summary>
    public bool IsIn(string other) => string.Equals(Full(folder), Full(other), StringComparison.Ordinal);

    public Result<T> Read<T>(string path, LayerFile file, Func<string, T> read)
    {
        var real = PathOf(path);
        try
        {
            return file.Is(real) ? Result.Ok(read(real)) : File.Exists(real) ? new LayerFileChanged(path) : new LayerFileGone(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new LayerFileGone(path);
        }
    }

    // only a build replaces or removes them
    public IDisposable Hold() => this;

    public IPinnedContent Pin() => this;

    public string PathOf(string path) => Path.Combine(folder, path);

    public void Dispose()
    {
    }

    private static string Full(string path) => Path.GetFullPath(Path.TrimEndingDirectorySeparator(path));
}
