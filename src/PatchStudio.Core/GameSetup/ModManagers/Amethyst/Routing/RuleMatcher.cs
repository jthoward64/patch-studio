// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;

/// <summary>Matches files against one rule (<c>custom_rules.py</c> <c>_match_single_rule</c>).</summary>
internal sealed class RuleMatcher(RoutingRule rule)
{
    private readonly string[] _extensions = [.. rule.Extensions.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(e => e.Length)];
    private readonly Regex[] _filenames = [.. rule.Filenames.Select(FnMatch.Compile)];

    public RoutingRule Rule { get; } = rule;

    /// <returns>The length above a matched folder, -1 for a name or extension match, null for no match.</returns>
    public int? Match(string path)
    {
        var parts = path.Split('/');
        var filename = parts[^1];
        if (Rule.ExcludeExtensions.Any(e => filename.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }
        if (MatchFolder(path, parts) is { } stripLength)
        {
            return Rule.LooseOnly && stripLength != 0 ? null : stripLength;
        }
        if (Rule.LooseOnly && parts.Length > 1)
        {
            return null;
        }
        var matches = _extensions.Any(e => filename.EndsWith(e, StringComparison.OrdinalIgnoreCase) && filename.Length > e.Length)
            || _filenames.Any(n => n.IsMatch(filename));
        return matches ? -1 : null;
    }

    private int? MatchFolder(string path, string[] parts)
    {
        foreach (var folder in Rule.Folders)
        {
            if (folder.Contains('/', StringComparison.Ordinal))
            {
                var index = path.IndexOf(folder + "/", StringComparison.OrdinalIgnoreCase);
                if (index < 0 && path.EndsWith(folder, StringComparison.OrdinalIgnoreCase))
                {
                    index = path.Length - folder.Length;
                }
                if (index >= 0 && (index == 0 || path[index - 1] == '/'))
                {
                    return index;
                }
                continue;
            }
            var offset = 0;
            for (var i = 0; i < parts.Length - 1; i++)
            {
                if (parts[i].Equals(folder, StringComparison.OrdinalIgnoreCase))
                {
                    return offset;
                }
                offset += parts[i].Length + 1;
            }
        }
        return null;
    }
}
