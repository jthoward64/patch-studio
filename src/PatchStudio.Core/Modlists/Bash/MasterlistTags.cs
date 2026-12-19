// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda;

namespace PatchStudio.Core.Modlists.Bash;

/// <summary>The Bash tags LOOT's masterlist for a game suggests, as the build reads them from its submodule.</summary>
internal sealed class MasterlistTags
{
    private readonly Dictionary<string, List<Suggested>> _named = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly List<(Regex Name, Suggested Tag)> _patterns = [];

    private MasterlistTags(IEnumerable<string> lines)
    {
        foreach (var line in lines.Where(l => l.Length > 0))
        {
            var (name, tag, condition) = line.Split('\t') is [var n, var t, var c] ? (n, t, c) : throw new InvalidDataException($"a masterlist tag line of another shape: {line}");
            var suggested = new Suggested(tag.TrimStart('-'), !tag.StartsWith('-', StringComparison.Ordinal), condition.Length == 0 ? null : TagCondition.Parse(condition));
            // LOOT reads a name holding any of these as a regex
            if (name.AsSpan().IndexOfAny(":\\*?|") >= 0)
            {
                _patterns.Add((new Regex($"^(?:{name})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), suggested));
            }
            else if (_named.TryGetValue(name, out var tags))
            {
                tags.Add(suggested);
            }
            else
            {
                _named[name] = [suggested];
            }
        }
    }

    /// <summary>The table for a game; empty for one LOOT's masterlists here do not cover.</summary>
    public static MasterlistTags For(GameRelease release)
    {
        var game = release switch
        {
            GameRelease.SkyrimSE => "SkyrimSE",
            GameRelease.Fallout4 => "Fallout4",
            _ => null,
        };
        using var stream = game is null ? null : typeof(MasterlistTags).Assembly.GetManifestResourceStream($"PatchStudio.Core.BashTags.{game}.tsv");
        if (stream is null)
        {
            return new([]);
        }
        using var reader = new StreamReader(stream);
        return new(reader.ReadToEnd().Split('\n'));
    }

    /// <summary>The tags suggested for a plugin, and those it is to lose, as their conditions hold.</summary>
    public (IReadOnlySet<string> Added, IReadOnlySet<string> Removed) Of(string plugin, ITagFacts facts)
    {
        var suggested = (_named.TryGetValue(plugin, out var named) ? named : []).Concat(_patterns.Where(p => p.Name.IsMatch(plugin)).Select(p => p.Tag))
            .Where(s => s.Condition?.Holds(facts) ?? true).ToList();
        return (suggested.Where(s => s.Adds).Select(s => s.Tag).ToHashSet(StringComparer.OrdinalIgnoreCase),
            suggested.Where(s => !s.Adds).Select(s => s.Tag).ToHashSet(StringComparer.OrdinalIgnoreCase));
    }

    private sealed record Suggested(string Tag, bool Adds, TagCondition? Condition);
}
