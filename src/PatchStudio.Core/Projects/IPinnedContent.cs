// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Content of a layer's files that stays where it is on disk until disposed.</summary>
public interface IPinnedContent : IDisposable
{
    /// <summary>Where a file is on disk.</summary>
    /// <param name="path">Its path in the data folder, with forward slashes.</param>
    string PathOf(string path);
}
