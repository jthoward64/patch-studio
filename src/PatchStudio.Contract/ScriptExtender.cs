// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A game's script extender: its loader and runtime DLL in the game folder, its plugin folder, and the Address Library there.</summary>
/// <param name="Name">What the user sees, such as <c>SKSE</c>; its plugins' exports start with it, such as <c>SKSEPlugin_Version</c>.</param>
/// <param name="Loader">Its loader in the game folder.</param>
/// <param name="RuntimePrefix">The start of its runtime DLL's name, which the game's version follows.</param>
/// <param name="Plugins">Its plugin folder in the data folder.</param>
/// <param name="AddressLibraries">The names the Address Library's file takes, each followed by the game's version, such as <c>versionlib-1-6-1170-0.bin</c>.</param>
public sealed record ScriptExtender(string Name, string Loader, string RuntimePrefix, string Plugins, IReadOnlyList<string> AddressLibraries)
{
    /// <summary>The runtime DLL for a game version: the first three parts of the version, such as <c>skse64_1_6_1170.dll</c>.</summary>
    /// <param name="game">The game's version.</param>
    public string Runtime(Version game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return $"{RuntimePrefix}{game.Major}_{game.Minor}_{game.Build}.dll";
    }

    /// <summary>The Address Library files any of which serves a game version.</summary>
    /// <param name="game">The game's version.</param>
    public IEnumerable<string> AddressLibrary(Version game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return AddressLibraries.Select(n => $"{n}-{game.Major}-{game.Minor}-{Math.Max(game.Build, 0)}-{Math.Max(game.Revision, 0)}.bin");
    }
}
