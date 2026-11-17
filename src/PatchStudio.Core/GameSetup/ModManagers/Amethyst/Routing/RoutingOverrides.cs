// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;

/// <summary>The user's <c>routing_rules.json</c>, merged over the built-in rules (<c>routing_rules.py</c> <c>_resolve</c>).</summary>
internal static class RoutingOverrides
{
    /// <returns>Saved rows in order, then built-ins they do not mention; disabled rules removed.</returns>
    public static List<RoutingRule> Apply(List<RoutingRule> builtIn, JsonElement overrides)
    {
        var available = builtIn.ToDictionary(r => r.Id, StringComparer.Ordinal);
        var resolved = new List<(RoutingRule Rule, bool Disabled)>();
        foreach (var row in overrides.GetProperty("rules").EnumerateArray())
        {
            var id = row.GetProperty("id").GetString()!;
            var edits = row.GetProperty("edits");
            var disabled = row.GetProperty("disabled").GetBoolean();
            var moved = row.Flag("moved") ?? false;
            if (row.Object("defaults") is not { } defaults)
            {
                resolved.Add((Edit(new RoutingRule(id, ""), edits), disabled));
            }
            else if (available.Remove(id, out var current))
            {
                resolved.Add((Edit(current, edits), disabled));
            }
            else if (edits.EnumerateObject().Any() || disabled || moved)
            {
                resolved.Add((Edit(Edit(new RoutingRule(id, ""), defaults), edits), disabled));
            }
        }
        return [.. resolved.Where(r => !r.Disabled).Select(r => r.Rule), .. builtIn.Where(r => available.ContainsKey(r.Id))];
    }

    private static RoutingRule Edit(RoutingRule rule, JsonElement values)
    {
        foreach (var field in values.EnumerateObject())
        {
            var value = field.Value;
            rule = field.Name switch
            {
                "dest" => rule with { Dest = value.GetString() ?? "" },
                "extensions" => rule with { Extensions = [.. value.Strings()] },
                "folders" => rule with { Folders = [.. value.Strings()] },
                "filenames" => rule with { Filenames = [.. value.Strings()] },
                "exclude_extensions" => rule with { ExcludeExtensions = [.. value.Strings()] },
                "loose_only" => rule with { LooseOnly = value.GetBoolean() },
                "flatten" => rule with { Flatten = value.GetBoolean() },
                "include_siblings" => rule with { IncludeSiblings = value.GetBoolean() },
                "to_prefix" => rule with { ToPrefix = value.GetBoolean() },
                _ => rule,
            };
        }
        return rule;
    }
}
