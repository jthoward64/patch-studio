// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using YamlDotNet.RepresentationModel;

namespace PatchStudio.BashTags.Generator;

/// <summary>The Bash tags a LOOT masterlist suggests for plugins, of those PatchStudio reads.</summary>
internal static partial class MasterlistTags
{
    /// <summary>The tags kept; the merges of leveled lists and inventories read these.</summary>
    private static readonly HashSet<string> Kept = ["Delev", "Relev", "Invent.Add", "Invent.Change", "Invent.Remove"];

    /// <summary>The functions a kept tag's condition may call; the reader of the table answers these.</summary>
    private static readonly HashSet<string> Functions = ["file", "active", "checksum"];

    /// <summary>Each tag of each plugin entry, a removal written with a leading minus, its condition empty when it has none.</summary>
    /// <param name="masterlist">The masterlist's text.</param>
    /// <param name="prelude">The prelude's text, which stands in for the masterlist's own prelude as LOOT reads it.</param>
    /// <exception cref="InvalidDataException">A plugin entry or tag of a shape not known here, or a condition calling another function.</exception>
    public static IReadOnlyList<(string Plugin, string Tag, string Condition)> Read(string masterlist, string prelude)
    {
        var yaml = new YamlStream();
        using (var text = new StringReader(WithPrelude(masterlist, prelude)))
        {
            yaml.Load(text);
        }
        var root = yaml.Documents[0].RootNode as YamlMappingNode ?? throw new InvalidDataException("the masterlist is not a mapping");
        if (!root.Children.TryGetValue(new YamlScalarNode("plugins"), out var listed))
        {
            return [];
        }
        var plugins = listed as YamlSequenceNode ?? throw new InvalidDataException("plugins is not a list");
        List<(string, string, string)> table = [];
        foreach (var entry in plugins)
        {
            var plugin = entry as YamlMappingNode ?? throw new InvalidDataException($"a plugin entry at {entry.Start} is not a mapping");
            var name = Scalar(plugin, "name") ?? throw new InvalidDataException($"the plugin entry at {entry.Start} has no name");
            if (!plugin.Children.TryGetValue(new YamlScalarNode("tag"), out var tags))
            {
                continue;
            }
            foreach (var tag in tags as YamlSequenceNode ?? throw new InvalidDataException($"{name}: tag is not a list"))
            {
                var (value, condition) = tag switch
                {
                    YamlScalarNode { Value: { } plain } => (plain, ""),
                    YamlMappingNode map when map.Children.Keys.All(k => k is YamlScalarNode { Value: "name" or "condition" }) =>
                        (Scalar(map, "name") ?? throw new InvalidDataException($"{name}: a tag at {tag.Start} has no name"), Scalar(map, "condition") ?? ""),
                    _ => throw new InvalidDataException($"{name}: the tag at {tag.Start} is of a shape not known here"),
                };
                if (!Kept.Contains(value.TrimStart('-')))
                {
                    continue;
                }
                if (FunctionCall().Matches(condition).Select(m => m.Groups[1].Value).FirstOrDefault(f => !Functions.Contains(f)) is { } unknown)
                {
                    throw new InvalidDataException($"{name}: the condition of {value} calls {unknown}, which is not read: {condition}");
                }
                table.Add((name, value, condition));
            }
        }
        return table;
    }

    // the masterlist's prelude block, up to its next top-level key, replaced by the prelude indented under it
    private static string WithPrelude(string masterlist, string prelude)
    {
        var lines = masterlist.Split('\n');
        var start = Array.FindIndex(lines, l => l.TrimEnd() == "prelude:");
        if (start < 0)
        {
            return masterlist;
        }
        var end = Array.FindIndex(lines, start + 1, l => l.Length > 0 && !char.IsWhiteSpace(l[0]) && !l.StartsWith('#'));
        var indented = prelude.Split('\n').Select(l => l.Length == 0 ? l : "  " + l);
        return string.Join('\n', [.. lines[..(start + 1)], .. indented, .. end < 0 ? [] : lines[end..]]);
    }

    private static string? Scalar(YamlMappingNode map, string key) =>
        map.Children.TryGetValue(new YamlScalarNode(key), out var node) && node is YamlScalarNode { Value: { } value } ? value : null;

    [GeneratedRegex(@"\b([a-z_]+)\(")]
    private static partial Regex FunctionCall();
}
