// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>Refuses operations the virtual data folder does not support, so they fail plainly instead of touching the disk.</summary>
internal sealed class DataFolderGuard(VirtualDataPath paths)
{
    /// <returns><paramref name="real"/>, when no path is inside the virtual data folder.</returns>
    /// <exception cref="NotSupportedException">A path is inside the virtual data folder.</exception>
    public T Outside<T>(T real, string member, params ReadOnlySpan<string?> pathArguments)
    {
        foreach (var path in pathArguments)
        {
            if (paths.ToData(path) is not null)
            {
                throw new NotSupportedException($"{member} is not supported in the virtual data folder: {path}");
            }
        }
        return real;
    }
}
