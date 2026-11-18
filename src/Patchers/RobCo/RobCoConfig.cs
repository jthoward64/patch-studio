// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>The installed RobCo Patcher lines for the item patchers, as RobCo Patcher 6 reads them.</summary>
internal sealed class RobCoConfig
{
    private readonly ProblemLog _problems = new();
    private readonly Dictionary<string, List<RobCoLine>> _lines = [with(StringComparer.Ordinal)];

    public IReadOnlyList<string> Problems => _problems.Lines;

    /// <summary>A folder's lines in the order RobCo applies them.</summary>
    public IReadOnlyList<RobCoLine> Lines(string folder) => _lines.GetValueOrDefault(folder) ?? [];

    /// <summary>Whether a line adds or removes biped slots.</summary>
    public bool ChangesSlots => _lines.Values.Any(lines => lines.Any(l => l.SlotsAdd.Count + l.SlotsRemove.Count > 0));

    public static RobCoConfig Read(IModlistContext modlist, IEnumerable<RuleType> types)
    {
        var config = new RobCoConfig();
        var settings = IniValues.Open(modlist, RobCoFormat.Settings);
        foreach (var type in types.Where(RobCoFormat.Evaluated).DistinctBy(t => t.Folder))
        {
            if (!RuleFormat.Enabled(settings, type.Switch))
            {
                continue;
            }
            var lines = config._lines[type.Folder] = [];
            foreach (var path in RuleFiles.List(modlist, $"{RobCoFormat.Root}/{type.Folder}", StringComparison.Ordinal))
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
                    if (RobCoLine.Parse(line, new RuleSource(path, number), type, out var unsupported) is { } parsed)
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
}
