// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>The installed BOS configs as lines, file by file in byte order (Manager.cpp:16-95); forms are looked up later.</summary>
internal sealed class BosConfig
{
    private readonly ProblemLog _problems = new();
    private readonly List<BosLine> _lines = [];

    /// <summary>Every line BOS keeps, in file and section order.</summary>
    public IReadOnlyList<BosLine> Lines => _lines;

    public IReadOnlyList<UnreadLines> Problems => _problems.Lines;

    // the installed files as read, held so a framework opened again while this config lives shares them
    private readonly List<FileLines> _read = [];

    public static BosConfig Read(IModlistContext modlist)
    {
        var config = new BosConfig();
        foreach (var path in BosFiles.List(modlist))
        {
            var file = InstalledReads.Of(modlist, path, "bos file", "", () => FileLines.Of(modlist, path));
            config._read.Add(file);
            config._lines.AddRange(file.Lines);
            foreach (var (problem, source) in file.Problems)
            {
                config._problems.Add(problem, source);
            }
        }
        return config;
    }

    // a file's lines BOS keeps, with why some are not reproduced
    private sealed record FileLines(IReadOnlyList<BosLine> Lines, IReadOnlyList<(UnreadReason Problem, string Source)> Problems)
    {
        public static FileLines Of(IModlistContext modlist, string path)
        {
            List<BosLine> lines = [];
            List<(UnreadReason, string)> problems = [];
            foreach (var section in BosIni.Read(modlist, path))
            {
                Add(path, section, lines, problems);
            }
            return new FileLines(lines, problems);
        }
    }

    private static void Add(string path, BosIniSection section, List<BosLine> lines, List<(UnreadReason Problem, string Source)> problems)
    {
        var bar = section.Name.IndexOf('|', StringComparison.Ordinal);
        var kind = bar >= 0
            ? (section.Name[..bar] == "Forms" ? BosKind.ConditionalForms : BosKind.ConditionalTransforms)
            : section.Name switch
            {
                "Forms" => BosKind.Forms,
                "Transforms" or "Properties" => BosKind.Transforms,
                _ => BosKind.References,
            };
        // only the text after the first | is read; no condition is trimmed
        var conditionText = bar >= 0 ? section.Name[(bar + 1)..].Split('|')[0] : null;
        List<BosCondition> conditions = conditionText is null ? [] : [.. conditionText.Split(',').Select(c => c is ['-', .. var rest] ? new BosCondition(rest, true) : new BosCondition(c, false))];
        var group = conditionText is null ? null : $"{path}|{conditionText}";
        foreach (var (source, text) in section.Lines)
        {
            var line = new BosLine(source, kind, group, conditions, section.Name, text);
            if (Problem(line) is { } problem)
            {
                problems.Add((problem.Reason, source.ToString()));
                if (problem.LeftOut)
                {
                    continue;
                }
            }
            lines.Add(line);
        }
    }

    // why the line is not reproduced as BOS applies it, and whether it is left out rather than kept unsimulated
    private static (UnreadReason Reason, bool LeftOut)? Problem(BosLine line)
    {
        if (line.Fields.Length < 2)
        {
            return (UnreadReason.Skipped(Strings.NoSecondField), true);
        }
        var properties = line.Parsed;
        if (properties.Throws || line.ChancePercent is null)
        {
            return (UnreadReason.Failing(Strings.UnreadableValue), true);
        }
        if (line.ChancePercent < 100)
        {
            return (UnreadReason.Random(Strings.ChanceRoll), false);
        }
        if (line.Swaps && line.Fields[1].Contains(',', StringComparison.Ordinal))
        {
            return (UnreadReason.Random(Strings.SeveralForms), false);
        }
        return properties.Undecided ? (UnreadReason.Random(Strings.RangeValue), false) : null;
    }
}
