// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>An opened BSA or BA2.</summary>
internal interface IGameArchive
{
    /// <summary>The paths inside the archive, <c>/</c> separated.</summary>
    IReadOnlyList<string> Files { get; }

    /// <param name="path">A path from <see cref="Files"/>; either separator, any case.</param>
    /// <returns>The file's contents, decompressed.</returns>
    Stream Open(string path);

    /// <summary>Reads the start of a file, the rest not read where the archive allows.</summary>
    /// <param name="path">A path from <see cref="Files"/>; either separator, any case.</param>
    /// <param name="start">Filled as far as the file goes.</param>
    /// <returns>How much was filled.</returns>
    int ReadStart(string path, Span<byte> start)
    {
        using var file = Open(path);
        return file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
    }

    /// <summary>A DDS texture from its first mip level no wider or taller than asked, the larger levels not read where the archive allows.</summary>
    /// <param name="path">A path from <see cref="Files"/>; either separator, any case.</param>
    /// <param name="maxSize">The largest width or height wanted.</param>
    Stream OpenTexture(string path, int maxSize)
    {
        using var file = Open(path);
        return DdsTrim.From(file, maxSize);
    }

    /// <summary>What a DDS texture's header says; null when the file is not a DDS.</summary>
    /// <param name="path">A path from <see cref="Files"/>; either separator, any case.</param>
    DdsFacts? Facts(string path)
    {
        using var file = Open(path);
        return DdsFacts.Read(file);
    }
}
