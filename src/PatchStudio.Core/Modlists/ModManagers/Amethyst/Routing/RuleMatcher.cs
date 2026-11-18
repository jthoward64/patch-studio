// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst.Routing;

/// <summary>Matches files against one rule (<c>custom_rules.py</c> <c>_match_single_rule</c>).</summary>
internal sealed class RuleMatcher(RoutingRule rule)
{
    private readonly string[] _excluded = [.. rule.ExcludeExtensions];
    private readonly string[] _extensions = [.. rule.Extensions.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(e => e.Length)];
    private readonly Regex[] _filenames = [.. rule.Filenames.Select(FnMatch.Compile)];
    // a folder naming a path is found by its text followed by a slash; a single folder by a segment
    private readonly (string Folder, string? WithSlash)[] _folders = [.. rule.Folders.Select(f => (f, f.Contains('/', StringComparison.Ordinal) ? f + "/" : null))];

    public RoutingRule Rule { get; } = rule;

    /// <returns>The length above a matched folder, -1 for a name or extension match, null for no match.</returns>
    public int? Match(string path)
    {
        var filename = path.AsSpan(path.LastIndexOf('/', StringComparison.Ordinal) + 1);
        foreach (var excluded in _excluded)
        {
            if (filename.EndsWith(excluded, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
        }
        if (MatchFolder(path) is { } stripLength)
        {
            return Rule.LooseOnly && stripLength != 0 ? null : stripLength;
        }
        if (Rule.LooseOnly && path.Contains('/', StringComparison.Ordinal))
        {
            return null;
        }
        foreach (var extension in _extensions)
        {
            if (filename.EndsWith(extension, StringComparison.OrdinalIgnoreCase) && filename.Length > extension.Length)
            {
                return -1;
            }
        }
        foreach (var name in _filenames)
        {
            if (name.IsMatch(filename))
            {
                return -1;
            }
        }
        return null;
    }

    private int? MatchFolder(string path)
    {
        foreach (var (folder, withSlash) in _folders)
        {
            if (withSlash is not null)
            {
                var index = path.IndexOf(withSlash, StringComparison.OrdinalIgnoreCase);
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
            // every segment but the file name
            var offset = 0;
            for (var slash = path.IndexOf('/', StringComparison.Ordinal); slash >= 0; slash = path.IndexOf('/', offset, StringComparison.Ordinal))
            {
                if (path.AsSpan(offset, slash - offset).Equals(folder, StringComparison.OrdinalIgnoreCase))
                {
                    return offset;
                }
                offset = slash + 1;
            }
        }
        return null;
    }
}
