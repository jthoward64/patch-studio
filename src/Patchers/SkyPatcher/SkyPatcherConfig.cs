// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>The installed SkyPatcher lines for the item folders, as SkyPatcher 8 reads them.</summary>
internal sealed class SkyPatcherConfig
{
    private readonly ProblemLog _problems = new();
    private readonly Dictionary<string, List<SkyPatcherLine>> _lines = [with(StringComparer.Ordinal)];

    public IReadOnlyList<string> Problems => _problems.Lines;

    /// <summary>A folder's lines in the order SkyPatcher applies them.</summary>
    public IReadOnlyList<SkyPatcherLine> Lines(string folder) => _lines.GetValueOrDefault(folder) ?? [];

    /// <summary>Whether a line adds or removes biped slots.</summary>
    public bool ChangesSlots => _lines.Values.Any(lines => lines.Any(l => l.SlotsAdd.Count + l.SlotsRemove.Count > 0));

    public static SkyPatcherConfig Read(IModlistContext modlist, RuleFormat format)
    {
        var config = new SkyPatcherConfig();
        var settings = IniValues.Open(modlist, format.Settings);
        foreach (var type in format.Types.Values.Where(t => SkyPatcherFilters.IsItemFolder(t.Folder)).DistinctBy(t => t.Folder))
        {
            if (!RuleFormat.Enabled(settings, type.Switch))
            {
                continue;
            }
            var lines = config._lines[type.Folder] = [];
            foreach (var path in RuleFiles.List(modlist, $"{format.Root}/{type.Folder}", StringComparison.OrdinalIgnoreCase))
            {
                using var reader = new StreamReader(modlist.OpenFile(path)!);
                var number = 0;
                while (reader.ReadLine() is { } text)
                {
                    number++;
                    if (text.Trim().Length == 0)
                    {
                        continue;
                    }
                    if (SkyPatcherLine.Parse(text, new RuleSource(path, number), type, modlist, out var unsupported) is { } line)
                    {
                        lines.Add(line);
                        foreach (var ignored in line.Ignored)
                        {
                            config._problems.Add($"keys this reproduction does not apply ({ignored})", $"{path}:{number}");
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
