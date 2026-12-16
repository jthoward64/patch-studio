// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Fingerprints of what runs read, as the modlist and the project's Edits stand.</summary>
internal static class InputFingerprints
{
    /// <summary>The file's mod and stamp; empty when absent.</summary>
    public static string File(ModlistContext modlist, string path) =>
        modlist.Data.Stamp(path) is { Stamp: { } at } ? $"{modlist.ModOf(path)}|{at.Length}|{at.Ticks}" : modlist.Data.TryGet(path, out _) ? $"{modlist.ModOf(path)}|archived" : "";

    /// <summary>A hash of what the folder holds.</summary>
    public static string Listing(ModlistContext modlist, string folder) => Hash(string.Join('\n', modlist.Data.FilesUnder(folder).Order(StringComparer.OrdinalIgnoreCase)));

    /// <summary>A hash of the game and each active plugin in order with its stamp, as the files stand now.</summary>
    public static string Plugins(GameData data) => Hash(Caching.LoadOrderStamp.Of(data, 0) ?? string.Join('\n', data.LoadOrder.Active.Select(p => p.ModKey.FileName)));

    /// <summary>Inputs of reading only these files, such as an import's.</summary>
    public static RunInputs OfFiles(ModlistContext modlist, IEnumerable<string> paths) =>
        RunInputs.None with { Files = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(p => p, p => File(modlist, p), StringComparer.OrdinalIgnoreCase) };

    public static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
}
