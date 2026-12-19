// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Games;

/// <summary>The game's executable in its game folder.</summary>
public static class GameExecutable
{
    /// <summary>The executable's file version; null when it is missing or carries none.</summary>
    /// <param name="source">The modlist's data source.</param>
    public static Version? Version(DataSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var path = Path.Combine(source.GameDirectory, GameInfo.Of(source.Release).Executable);
        return File.Exists(path) ? PeVersion.Of(path) : null;
    }

    /// <summary>The script extender's version, from its loader's file version; null when the loader is missing or its version is not one the
    /// extender uses.</summary>
    /// <param name="source">The modlist's data source.</param>
    public static Version? ExtenderVersion(DataSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var game = GameInfo.Of(source.Release);
        var path = Path.Combine(source.GameDirectory, game.Extender.Loader);
        return File.Exists(path) && PeVersion.Of(path) is { } loader ? game.ExtenderLayout.LoaderVersion(loader) : null;
    }
}
