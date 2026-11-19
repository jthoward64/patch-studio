// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>A folder of JSON files named for plugins, <c>Plugin.json</c> each, as Exit-9B's SKSE plugins read them through the data handler's files.</summary>
public static class PluginJson
{
    /// <summary>Reads each active plugin's file, in load order, as jsoncpp parses it.</summary>
    /// <param name="modlist">The data folder and load order.</param>
    /// <param name="folder">The folder, relative to the data folder.</param>
    /// <param name="read">Given each file's name and root.</param>
    /// <param name="failed">Given each file that does not parse, with why.</param>
    /// <returns>The folder's JSON files no active plugin names.</returns>
    public static IReadOnlyList<string> Each(IModlistContext modlist, string folder, Action<string, JsonElement> read, Action<string, string> failed)
    {
        var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var plugin in modlist.LoadOrder)
        {
            var file = Path.ChangeExtension(plugin.FileName.String, "json");
            using var stream = modlist.OpenFile($"{folder}/{file}");
            if (stream is null)
            {
                continue;
            }
            named.Add(file);
            JsonDocument document;
            try
            {
                document = Jsoncpp.Parse(stream);
            }
            catch (JsonException e)
            {
                failed(file, e.Message);
                continue;
            }
            using (document)
            {
                read(file, document.RootElement);
            }
        }
        return [.. modlist.FilesUnder(folder).Select(Path.GetFileName).OfType<string>().Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !named.Contains(f))];
    }
}
