// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>A section of a BOS config with its lines, as BOS reads it.</summary>
/// <param name="Name">The name as first spelled; empty for lines before any header.</param>
/// <param name="Lines">Each line's key text with where it is, in file order.</param>
internal sealed record BosIniSection(string Name, IReadOnlyList<(RuleSource Source, string Text)> Lines);

/// <summary>A <c>_SWAP.ini</c> as SimpleIni 4.26 reads it for BOS: key-only lines, sections and lines in the order first seen, a section repeated
/// merged into the first, a line repeated in a section counted once (Manager.cpp:28-95, SimpleIni.h).</summary>
internal static class BosIni
{
    public static IReadOnlyList<BosIniSection> Read(IModlistContext modlist, string path) =>
    [
        .. IniFile.Read(modlist, path, keyOnly: true)
            .Select(s => new BosIniSection(s.Name, [.. s.Entries.DistinctBy(e => e.Key, StringComparer.OrdinalIgnoreCase).Select(e => (e.Source, e.Key))]))
            .Where(s => s.Lines.Count > 0),
    ];
}
