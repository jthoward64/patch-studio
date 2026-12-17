// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers.Amethyst.Routing;

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>Names Amethyst never deploys: its own for Bethesda games (<c>bethesda_base.py</c>), changed by the game's <c>conflict_blacklist.json</c>.</summary>
internal sealed class AmethystBlacklist
{
    private const string OverridesFile = "conflict_blacklist.json";

    private readonly FnMatch[] _files;
    private readonly FnMatch[] _folders;

    private AmethystBlacklist(IEnumerable<string> files, IEnumerable<string> folders) =>
        (_files, _folders) = ([.. files.Select(FnMatch.Compile)], [.. folders.Select(FnMatch.Compile)]);

    /// <param name="gameConfigDirectory">Amethyst's per-game config folder, when there is one.</param>
    public static AmethystBlacklist Load(string? gameConfigDirectory)
    {
        using var overrides = gameConfigDirectory is null ? null : JsonElements.ParseFile(Path.Combine(gameConfigDirectory, OverridesFile));
        IEnumerable<string> Patterns(string kind, params string[] builtIn)
        {
            IEnumerable<string> Saved(string key) =>
                overrides is not null && overrides.RootElement.TryGetProperty(key, out var patterns) ? patterns.Strings().Select(p => p.Trim()) : [];
            return builtIn.Except(Saved("disabled_" + kind), StringComparer.OrdinalIgnoreCase).Concat(Saved(kind));
        }
        return new AmethystBlacklist(Patterns("files", "info.xml", "*read*.txt", "*.md", "*.url", "*.zip"), Patterns("folders", "src"));
    }

    /// <param name="path">Where the mod's file goes before any routing, <c>/</c> separated.</param>
    public bool Contains(string path)
    {
        var start = 0;
        for (var slash = path.IndexOf('/', StringComparison.Ordinal); slash >= 0; slash = path.IndexOf('/', start, StringComparison.Ordinal))
        {
            if (Matches(_folders, path.AsSpan(start, slash - start)))
            {
                return true;
            }
            start = slash + 1;
        }
        return Matches(_files, path.AsSpan(start));
    }

    private static bool Matches(FnMatch[] patterns, ReadOnlySpan<char> name)
    {
        foreach (var pattern in patterns)
        {
            if (pattern.IsMatch(name))
            {
                return true;
            }
        }
        return false;
    }
}
