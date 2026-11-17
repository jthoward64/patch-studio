// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Archives;

namespace PatchStudio.Core.GameSetup.Archives;

/// <summary>A BSA, read through Mutagen.</summary>
internal sealed class BsaArchive : IGameArchive
{
    private readonly Dictionary<string, IArchiveFile> _files = [with(StringComparer.OrdinalIgnoreCase)];

    public BsaArchive(GameRelease release, string path)
    {
        foreach (var file in Archive.CreateReader(release, path).Files)
        {
            _files[DataPath.Normalize(file.Path)] = file;
        }
        Files = [.. _files.Keys];
    }

    public IReadOnlyList<string> Files { get; }

    public Stream Open(string path) => _files[DataPath.Normalize(path)].AsStream();
}
