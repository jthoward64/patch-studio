// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Patchers.Health;

/// <summary>A game's script extender: its loader and runtime DLL in the game folder, its plugin folder, and the Address Library there.</summary>
/// <param name="Name">What the user sees, such as <c>SKSE</c>.</param>
/// <param name="Loader">Its loader in the game folder.</param>
/// <param name="RuntimePrefix">The start of its runtime DLL's name, which the game's version follows.</param>
/// <param name="Plugins">Its plugin folder in the data folder.</param>
/// <param name="AddressLibraries">The names the Address Library's file takes, each followed by the game's version, such as <c>versionlib-1-6-1170-0.bin</c>.</param>
internal sealed record ScriptExtender(string Name, string Loader, string RuntimePrefix, string Plugins, IReadOnlyList<string> AddressLibraries)
{
    public static ScriptExtender? Of(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => new("SKSE", "skse64_loader.exe", "skse64_", "SKSE/Plugins", ["versionlib", "version"]),
        GameCategory.Fallout4 => new("F4SE", "f4se_loader.exe", "f4se_", "F4SE/Plugins", ["version"]),
        _ => null,
    };

    /// <summary>The runtime DLL for a game version: the first three parts of the version, such as <c>skse64_1_6_1170.dll</c>.</summary>
    public string Runtime(Version game) => $"{RuntimePrefix}{game.Major}_{game.Minor}_{game.Build}.dll";

    /// <summary>The Address Library files any of which serves a game version.</summary>
    public IEnumerable<string> AddressLibrary(Version game) =>
        AddressLibraries.Select(n => $"{n}-{game.Major}-{game.Minor}-{Math.Max(game.Build, 0)}-{Math.Max(game.Revision, 0)}.bin");
}
