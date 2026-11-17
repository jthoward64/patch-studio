// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PatchStudio.Core.GameSetup;

/// <summary>An Amethyst routing rule. Companion, mirror and sibling options need the whole mod and are not applied.</summary>
internal sealed record RoutingRule(string Id, string Dest)
{
    public IReadOnlyList<string> Extensions { get; init; } = [];

    public IReadOnlyList<string> Folders { get; init; } = [];

    public IReadOnlyList<string> Filenames { get; init; } = [];

    public IReadOnlyList<string> ExcludeExtensions { get; init; } = [];

    public bool LooseOnly { get; init; }

    public bool Flatten { get; init; }

    public bool IncludeSiblings { get; init; }

    public bool ToPrefix { get; init; }
}

/// <summary>Where Amethyst deploys a mod's file: its routing rules, as <c>compute_routed_dest</c> applies them.</summary>
internal sealed class AmethystRouting
{
    private const string OverridesFile = "routing_rules.json";

    private readonly IReadOnlyList<CompiledRule> _rules;

    private AmethystRouting(IEnumerable<RoutingRule> rules) => _rules = [.. rules.Select(r => new CompiledRule(r))];

    public static readonly AmethystRouting None = new([]);

    /// <param name="gameName">Amethyst's name for the game, as its staging folder is named.</param>
    /// <param name="gameConfigDirectory">Amethyst's per-game config folder, when there is one.</param>
    public static AmethystRouting Load(string gameName, string? gameConfigDirectory)
    {
        var builtIn = BuiltIn(gameName);
        var overrides = gameConfigDirectory is null ? null : Path.Combine(gameConfigDirectory, OverridesFile);
        return new AmethystRouting(overrides is not null && File.Exists(overrides) ? Resolve(builtIn, File.ReadAllText(overrides)) : builtIn);
    }

    /// <param name="layerPath">Relative to the mod's folder, <c>/</c> separated, cased as on disk.</param>
    /// <returns>Whether a rule claims the file, and if so its game-root-relative destination; null for the Wine prefix.</returns>
    public (bool Claimed, string? Destination) Route(string layerPath)
    {
        foreach (var rule in _rules)
        {
            if (rule.Match(layerPath) is not { } stripLength)
            {
                continue;
            }
            if (rule.Rule.ToPrefix)
            {
                return (true, null);
            }
            var tail = rule.Rule switch
            {
                { IncludeSiblings: true } when layerPath.Contains('/', StringComparison.Ordinal) => layerPath,
                { Flatten: true } when stripLength >= 0 => layerPath[stripLength..].TrimStart('/'),
                { Flatten: true } => layerPath[(layerPath.LastIndexOf('/') + 1)..],
                _ => layerPath,
            };
            var dest = rule.Rule.Dest.Replace('\\', '/').Trim('/');
            return (true, dest.Length == 0 ? tail : dest + "/" + tail);
        }
        return (false, null);
    }

    // Amethyst's built-in rules for the game (skyrim_se.py, fallout_4.py; saves rule from fallout_3.py)
    private static List<RoutingRule> BuiltIn(string gameName) => gameName switch
    {
        "Skyrim Special Edition" =>
        [
            new("skyrim_se:37111f7bfb46", "") { Filenames = ["d3dx9_42.dll"], Flatten = true },
            new("skyrim_se:a84e7a154053", "") { Filenames = ["skse64_1*.dll"], Flatten = true, LooseOnly = true },
            new("skyrim_se:e772bb9074f3", "") { Filenames = ["skse64_loader.exe"], Flatten = true, LooseOnly = true },
            new("skyrim_se:44bc033720c3", "") { Filenames = ["d3dcompiler_47.dll"], Flatten = true, LooseOnly = true },
            new("skyrim_se:e39e7c9da11d", "Data/SKSE/Plugins/CharGen/Presets") { Extensions = [".jslot"], Flatten = true },
            new("skyrim_se:92efaebf878e", "") { Filenames = ["d3d11.dll", "d3dcompiler_46e.dll", "enblocal.ini", "enbseries.ini"], Flatten = true },
            new("skyrim_se:112bbe22ee8d", "") { Folders = ["enbseries"], Flatten = true },
            new("fallout_3:7dd628b5eb3e", "Saves") { Extensions = [".ess"], Flatten = true, ToPrefix = true },
        ],
        "Fallout 4" =>
        [
            new("fallout_4:21658df1edd5", "") { Filenames = ["f4se_loader.exe"], Flatten = true, LooseOnly = true },
            new("fallout_4:952082ae0722", "") { Filenames = ["f4se*.dll"], Flatten = true, LooseOnly = true },
            new("fallout_4:42b2892ccb1f", "") { Folders = ["Data"], Flatten = true, LooseOnly = true },
            new("fallout_4:1787289cbcae", "") { Filenames = ["CustomControlMap.txt"], Flatten = true, LooseOnly = true },
            new("fallout_3:7dd628b5eb3e", "Saves") { Extensions = [".fos"], Flatten = true, ToPrefix = true },
        ],
        _ => [],
    };

    // routing_rules.json: saved rows in order, then built-ins it does not mention (routing_rules.py _resolve)
    private static List<RoutingRule> Resolve(List<RoutingRule> builtIn, string json)
    {
        using var document = JsonDocument.Parse(json);
        var available = builtIn.ToDictionary(r => r.Id, StringComparer.Ordinal);
        var resolved = new List<(RoutingRule Rule, bool Disabled)>();
        foreach (var row in document.RootElement.GetProperty("rules").EnumerateArray())
        {
            var id = row.GetProperty("id").GetString()!;
            var edits = row.GetProperty("edits");
            var disabled = row.GetProperty("disabled").GetBoolean();
            var moved = row.TryGetProperty("moved", out var m) && m.GetBoolean();
            var hasDefaults = row.TryGetProperty("defaults", out var defaults) && defaults.ValueKind == JsonValueKind.Object;
            if (!hasDefaults)
            {
                resolved.Add((Apply(new RoutingRule(id, ""), edits), disabled));
            }
            else if (available.Remove(id, out var current))
            {
                resolved.Add((Apply(current, edits), disabled));
            }
            else if (edits.EnumerateObject().Any() || disabled || moved)
            {
                resolved.Add((Apply(Apply(new RoutingRule(id, ""), defaults), edits), disabled));
            }
        }
        return [.. resolved.Where(r => !r.Disabled).Select(r => r.Rule), .. builtIn.Where(r => available.ContainsKey(r.Id))];
    }

    private static RoutingRule Apply(RoutingRule rule, JsonElement values)
    {
        foreach (var field in values.EnumerateObject())
        {
            rule = field.Name switch
            {
                "dest" => rule with { Dest = field.Value.GetString() ?? "" },
                "extensions" => rule with { Extensions = Strings(field.Value) },
                "folders" => rule with { Folders = Strings(field.Value) },
                "filenames" => rule with { Filenames = Strings(field.Value) },
                "exclude_extensions" => rule with { ExcludeExtensions = Strings(field.Value) },
                "loose_only" => rule with { LooseOnly = field.Value.GetBoolean() },
                "flatten" => rule with { Flatten = field.Value.GetBoolean() },
                "include_siblings" => rule with { IncludeSiblings = field.Value.GetBoolean() },
                "to_prefix" => rule with { ToPrefix = field.Value.GetBoolean() },
                _ => rule,
            };
        }
        return rule;

        static string[] Strings(JsonElement array) => [.. array.EnumerateArray().Select(e => e.GetString() ?? "")];
    }

    private sealed class CompiledRule(RoutingRule rule)
    {
        private readonly string[] _extensions = [.. rule.Extensions.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(e => e.Length)];
        private readonly string[] _excluded = [.. rule.ExcludeExtensions];
        private readonly string[] _folders = [.. rule.Folders];
        private readonly Regex[] _filenames = [.. rule.Filenames.Select(Glob)];

        public RoutingRule Rule { get; } = rule;

        // _match_single_rule: the length stripped above a matched folder, -1 for a name or extension match, null for no match
        public int? Match(string path)
        {
            var parts = path.Split('/');
            var filename = parts[^1];
            if (_excluded.Any(e => filename.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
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
            if (_extensions.Any(e => filename.EndsWith(e, StringComparison.OrdinalIgnoreCase) && filename.Length > e.Length)
                || _filenames.Any(n => n.IsMatch(filename)))
            {
                return -1;
            }
            return null;
        }

        private int? MatchFolder(string path, string[] parts)
        {
            foreach (var folder in _folders)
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

        // fnmatch.fnmatchcase on lowercased names
        private static Regex Glob(string pattern)
        {
            var regex = new StringBuilder("^");
            for (var i = 0; i < pattern.Length; i++)
            {
                var c = pattern[i];
                if (c == '*')
                {
                    regex.Append(".*");
                }
                else if (c == '?')
                {
                    regex.Append('.');
                }
                else if (c == '[' && pattern.IndexOf(']', i + 2) is var end and > 0)
                {
                    var set = pattern[(i + 1)..end];
                    regex.Append('[').Append(set.StartsWith('!') ? "^" + Regex.Escape(set[1..]) : Regex.Escape(set)).Append(']');
                    i = end;
                }
                else
                {
                    regex.Append(Regex.Escape(c.ToString()));
                }
            }
            return new Regex(regex.Append('$').ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        }
    }
}
