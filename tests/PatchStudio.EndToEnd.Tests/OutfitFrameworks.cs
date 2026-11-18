// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>The plugins of Outfit Keyword Tagger's keyword groups, with the keywords at the IDs its catalogue gives them.</summary>
internal static class OutfitFrameworks
{
    /// <param name="game">Gets a plugin per framework.</param>
    /// <param name="groups">The groups' English names.</param>
    public static void Load(SkyrimMo2 game, params string[] groups) => Load(game, g => groups.Contains(g));

    public static void LoadAll(SkyrimMo2 game) => Load(game, _ => true);

    private static void Load(SkyrimMo2 game, Func<string, bool> wanted)
    {
        using var catalog = Catalog();
        var plugins = new Dictionary<string, SkyrimMod>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in catalog.RootElement.GetProperty("groups").EnumerateArray().Where(g => wanted(g.GetProperty("name_en").GetString()!)))
        {
            // KID makes those without an ID at game start, so no plugin defines them
            foreach (var keyword in group.GetProperty("keywords").EnumerateArray().Where(k => k.TryGetProperty("formID", out _)))
            {
                var file = keyword.TryGetProperty("plugin", out var own) ? own.GetString()! : group.GetProperty("plugin").GetString()!;
                // Skyrim.esm is the game's master, already there
                if (!plugins.TryGetValue(file, out var plugin))
                {
                    plugins[file] = plugin = file.Equals("Skyrim.esm", StringComparison.OrdinalIgnoreCase) ? game.Master : game.Plugin(ModKey.FromFileName(file));
                }
                // groups share some keywords
                var key = new FormKey(plugin.ModKey, Convert.ToUInt32(keyword.GetProperty("formID").GetString(), 16));
                if (!plugin.Keywords.ContainsKey(key))
                {
                    plugin.Keywords.Add(new Keyword(key, SkyrimRelease.SkyrimSE) { EditorID = keyword.GetProperty("editorID").GetString() });
                }
            }
        }
    }

    /// <summary>The catalogue as the outfit keywords patcher embeds it.</summary>
    public static JsonDocument Catalog()
    {
        using var stream = BuiltPatchers.Get("outfit").GetType().Assembly.GetManifestResourceStream("Keywords.json")!;
        return JsonDocument.Parse(stream);
    }
}
