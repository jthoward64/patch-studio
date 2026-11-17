// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>The installed rules, read as <c>CustomDataManager::LoadConfigs</c> does: one file per active plugin, in load order.</summary>
internal sealed class RuleFiles
{
    public const string Folder = "SKSE/Plugins/InventoryInjector";

    // jsoncpp's defaults: comments and trailing commas are accepted
    private static readonly JsonDocumentOptions Options = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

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
        foreach (var plugin in modlist.LoadOrder)
        {
            var file = Path.ChangeExtension(plugin.FileName.String, "json");
            using var stream = modlist.OpenFile($"{Folder}/{file}");
            if (stream is null)
            {
                continue;
            }
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(stream, Options);
            }
            catch (JsonException e)
            {
                problems.Add($"{file}: does not parse ({e.Message}); InventoryInjector skips the file");
                continue;
            }
            using (document)
            {
                if (document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty("rules", out var list) && list.ValueKind == JsonValueKind.Array)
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
            }
        }
        return new RuleFiles(rules, problems);
    }
}
