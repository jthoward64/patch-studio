// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>The installed rules, read as <c>CustomDataManager::LoadConfigs</c> does: one file per active plugin, in load order.</summary>
internal sealed class RuleFiles
{
    public const string Folder = "SKSE/Plugins/InventoryInjector";

    private RuleFiles(IReadOnlyList<InjectorRule> rules, IReadOnlyList<string> problems)
    {
        Rules = rules;
        Problems = problems;
    }

    public IReadOnlyList<InjectorRule> Rules { get; }

    /// <summary>Files that do not parse; InventoryInjector skips them whole.</summary>
    public IReadOnlyList<string> Problems { get; }

    public static RuleFiles Load(IModlistContext modlist)
    {
        var rules = new List<InjectorRule>();
        var problems = new List<string>();
        var unread = PluginJson.Each(
            modlist,
            Folder,
            (file, root) =>
            {
                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("rules", out var list) && list.ValueKind == JsonValueKind.Array)
                {
                    var index = 0;
                    foreach (var rule in list.EnumerateArray())
                    {
                        index++;
                        if (RuleParser.Parse(rule, file, index, path => modlist.FileExists($"Interface/{path}")) is { } parsed)
                        {
                            rules.Add(parsed);
                        }
                    }
                }
            },
            (file, error) => problems.Add($"{file}: does not parse ({error}); InventoryInjector skips the file"));
        if (unread.Count > 0)
        {
            problems.Add($"Not applied, since no active plugin has their names: {string.Join(", ", unread)}");
        }
        return new RuleFiles(rules, problems);
    }
}
