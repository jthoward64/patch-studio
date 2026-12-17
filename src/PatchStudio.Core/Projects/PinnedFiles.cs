// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>A layer's files at paths on disk that hold until disposed, for a program to read.</summary>
/// <param name="files">Each file's path on disk and what its layer lists of it, by its path in the data folder.</param>
/// <param name="content">What keeps them there; null for none.</param>
public sealed class PinnedFiles(IReadOnlyDictionary<string, (string Real, LayerFile File)> files, IPinnedContent? content) : IDisposable
{
    public IReadOnlyDictionary<string, (string Real, LayerFile File)> Files => files;

    public void Dispose() => content?.Dispose();
}
