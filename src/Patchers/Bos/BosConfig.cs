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

    public static BosConfig Read(IModlistContext modlist, BosVersion version)
    {
        var config = new BosConfig();
        foreach (var path in BosFiles.List(modlist, version))
        {
            var file = InstalledReads.Of(modlist, path, "bos file", version.Name, () => FileLines.Of(modlist, path, version));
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
        public static FileLines Of(IModlistContext modlist, string path, BosVersion version)
        {
            List<BosLine> lines = [];
            List<(UnreadReason, string)> problems = [];
            foreach (var section in BosIni.Read(modlist, path))
            {
                Add(version, section, lines, problems);
            }
            return new FileLines(lines, problems);
        }
    }

    private static void Add(BosVersion version, BosIniSection section, List<BosLine> lines, List<(UnreadReason Problem, string Source)> problems)
    {
        // only the text between the first two | is read
        var parts = section.Name.Split('|');
        var kind = parts.Length == 1 ? version.KindOf(section.Name) : parts[0] == "Forms" ? BosKind.ConditionalForms : BosKind.ConditionalTransforms;
        foreach (var (source, text) in section.Lines)
        {
            var line = new BosLine(version, source, kind, section.Name, parts.ElementAtOrDefault(1), text);
            if (Problem(line, version) is { } problem)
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
    private static (UnreadReason Reason, bool LeftOut)? Problem(BosLine line, BosVersion version)
    {
        if (line.Fields.Length < 2)
        {
            return (UnreadReason.Skipped(Strings.NoSecondField), true);
        }
        if (line.Properties.Throws || line.Chance is not { } chance)
        {
            return (UnreadReason.Failing(Strings.UnreadableValue), true);
        }
        if (version.Repeats(chance))
        {
            return null;
        }
        if (!chance.Certain)
        {
            return (UnreadReason.Random(Strings.ChanceRoll), false);
        }
        if (line.Swaps && line.Fields[1].Contains(',', StringComparison.Ordinal))
        {
            return (UnreadReason.Random(Strings.SeveralForms), false);
        }
        return line.Properties.Ranged ? (UnreadReason.Random(Strings.RangeValue), false) : null;
    }
}
