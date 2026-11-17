// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>The installed RobCo Patcher lines for the item patchers, as RobCo Patcher 6 reads them.</summary>
internal sealed class RobCoConfig
{
    public const string Root = "F4SE/Plugins/RobCo_Patcher";
    public const string Settings = "F4SE/Plugins/RobCo_Patcher.ini";

    private readonly ProblemLog _problems = new();
    private static readonly string[] PluginExtensions = [".esp", ".esm", ".esl"];

    private readonly Dictionary<string, List<RobCoLine>> _lines = [with(StringComparer.Ordinal)];

    public IReadOnlyList<string> Problems => _problems.Lines;

    /// <summary>A folder's lines in the order RobCo applies them.</summary>
    public IReadOnlyList<RobCoLine> Lines(string folder) => _lines.GetValueOrDefault(folder) ?? [];

    public static RobCoConfig Read(IModlistContext modlist, IEnumerable<RobCoType> types)
    {
        var config = new RobCoConfig();
        var settings = ReadSettings(modlist);
        foreach (var type in types.Where(t => t.Evaluated).DistinctBy(t => t.Folder))
        {
            if (settings?.Get("Patcher", type.Switch) is not "1")
            {
                continue;
            }
            var lines = config._lines[type.Folder] = [];
            foreach (var path in Files(modlist, type.Folder))
            {
                using var reader = new StreamReader(modlist.OpenFile(path)!);
                var number = 0;
                while (reader.ReadLine() is { } line)
                {
                    number++;
                    // only a line starting with '/' is a comment
                    if (line.Length == 0 || line[0] == '/' || line.Trim().Length == 0)
                    {
                        continue;
                    }
                    if (RobCoLine.Parse(line, type, out var unsupported) is { } parsed)
                    {
                        lines.Add(parsed);
                        foreach (var ignored in parsed.Ignored)
                        {
                            config._problems.Add(
                                ignored.StartsWith("filter", StringComparison.OrdinalIgnoreCase)
                                    ? $"filter keys RobCo Patcher does not read for {type.Folder}, so the rest of the line applies ({ignored})"
                                    : $"actions this reproduction does not apply ({ignored})",
                                $"{path}:{number}");
                        }
                    }
                    else
                    {
                        config._problems.Add(unsupported!, $"{path}:{number}");
                    }
                }
            }
        }
        return config;
    }

    // breadth first; a file named for a plugin is read only while that plugin is loaded
    private static IEnumerable<string> Files(IModlistContext modlist, string folder) =>
        modlist.FilesUnder($"{Root}/{folder}")
            .Where(p => p.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) && ForLoadedPlugin(modlist, Path.GetFileNameWithoutExtension(p)))
            .OrderBy(p => p.Count(c => c == '/'))
            .ThenBy(p => p, StringComparer.OrdinalIgnoreCase);

    private static bool ForLoadedPlugin(IModlistContext modlist, string name)
    {
        var at = PluginExtensions.Select(e => name.IndexOf(e, StringComparison.Ordinal)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
        return at < 0 || (ModKey.TryFromNameAndExtension(name[..(at + 4)]) is { } plugin && modlist.IsActive(plugin));
    }

    /// <summary><c>RobCo_Patcher.ini</c>; null when not installed.</summary>
    public static IniValues? ReadSettings(IModlistContext modlist)
    {
        using var stream = modlist.OpenFile(Settings);
        if (stream is null)
        {
            return null;
        }
        using var reader = new StreamReader(stream);
        return IniValues.Read(reader);
    }
}
