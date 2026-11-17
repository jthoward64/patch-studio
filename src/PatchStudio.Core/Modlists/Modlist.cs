// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Core.Modlists;

/// <summary>A game with its mods, as the user stores it and projects patch against it.</summary>
/// <param name="Id">What projects refer to it by.</param>
/// <param name="Name">Shown to the user.</param>
/// <param name="Source">Where its data comes from.</param>
/// <param name="ExcludedMods">Mods left out, by name.</param>
public sealed record Modlist(Guid Id, string Name, ModlistSource Source, IReadOnlyList<string> ExcludedMods)
{
    /// <summary>A modlist found on disk, with an id derived from its source so it is the same on every discovery.</summary>
    public static Modlist Discovered(string name, ModlistSource source) => new(ModlistIds.For(source), name, source, []);

    public OpenedModlist Open()
    {
        var source = Source.Open();
        var mods = source.Mods.Select(m => m.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new OpenedModlist(source.Excluding(ExcludedMods), [.. ExcludedMods.Where(m => !mods.Contains(m))]);
    }
}
