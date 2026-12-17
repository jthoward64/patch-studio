// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Where the content of layers' files is.</summary>
public interface ILayerContent
{
    /// <summary>Reads a file where it is.</summary>
    /// <param name="path">Its path in the data folder, with forward slashes.</param>
    /// <param name="file">What its layer lists of it.</param>
    /// <param name="read">Given the file's path on disk, which holds only for the call.</param>
    /// <returns><see cref="LayerFileGone"/> when it is not there, <see cref="LayerFileChanged"/> when another file is.</returns>
    Result<T> Read<T>(string path, LayerFile file, Func<string, T> read);

    /// <summary>Keeps the content from being removed until disposed.</summary>
    IDisposable Hold();

    /// <summary>Keeps every file at one path on disk until disposed.</summary>
    IPinnedContent Pin();
}
