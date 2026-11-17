// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.CraftingCategories;

/// <summary>The installed sections and categories, read as <c>ConfigLoader.cpp</c> does: one file per plugin, in the data handler's order.</summary>
internal static class CategoryFiles
{
    public const string Folder = "SKSE/Plugins/CraftingCategories";

    /// <returns>The categories, and what of the installed files was not read or not placed.</returns>
    public static (CategoryManager Manager, IReadOnlyList<string> Problems) Load(IModlistContext modlist)
    {
        var manager = new CategoryManager();
        var problems = new List<string>();
        var read = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var plugin in modlist.LoadOrder)
        {
            var file = Path.ChangeExtension(plugin.FileName.String, "json");
            using var stream = modlist.OpenFile($"{Folder}/{file}");
            if (stream is null)
            {
                continue;
            }
            read.Add(file);
            try
            {
                using var document = Jsoncpp.Parse(stream);
                Read(document.RootElement, manager);
            }
            catch (JsonException e)
            {
                problems.Add($"{file} does not parse ({e.Message}); CraftingCategories skips it too.");
            }
        }
        // the data handler lists every plugin file in the data folder, active or not, in an order not reproduced here
        var others = modlist.FilesUnder(Folder)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !read.Contains(f))
            .ToList();
        if (others.Count > 0)
        {
            problems.Add($"Not applied, since no active plugin has their names: {string.Join(", ", others)}; CraftingCategories reads them if such a plugin is in the data folder.");
        }
        return (manager, problems);
    }

    private static void Read(JsonElement root, CategoryManager manager)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return;
        }
        foreach (var (label, section) in Jsoncpp.Members(root.TryGetProperty("sections", out var sections) ? sections : default))
        {
            var priority = section.ValueKind == JsonValueKind.Object && section.TryGetProperty("priority", out var p) ? Math.Clamp(AsInt(p), 0, 100) : -1;
            manager.AddSection(label, priority, Keywords(section, "keywords"));
        }
        foreach (var (label, category) in Jsoncpp.Members(root.TryGetProperty("categories", out var categories) ? categories : default))
        {
            manager.AddCategory(label, AsString(category, "section"), Keywords(category, "keywords"));
        }
    }

    private static List<string> Keywords(JsonElement owner, string name) =>
        owner.ValueKind == JsonValueKind.Object && owner.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
            ? [.. list.EnumerateArray().Select(AsString)]
            : [];

    private static string AsString(JsonElement owner, string name) =>
        owner.ValueKind == JsonValueKind.Object && owner.TryGetProperty(name, out var value) ? AsString(value) : "";

    // Json::Value::asString and asInt for the kinds that convert
    private static string AsString(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString()!,
        JsonValueKind.Number => value.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => "",
    };

    private static int AsInt(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number => (int)value.GetDouble(),
        JsonValueKind.True => 1,
        _ => int.TryParse(AsString(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : 0,
    };
}
