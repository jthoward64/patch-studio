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

    // a file's lines BOS keeps, with why the others are left out
    private sealed record FileLines(IReadOnlyList<BosLine> Lines, IReadOnlyList<(UnreadReason Problem, RuleSource Source)> Problems)
    {
        public static FileLines Of(IModlistContext modlist, string path, BosVersion version)
        {
            List<BosLine> lines = [];
            List<(UnreadReason, RuleSource)> problems = [];
            foreach (var section in BosIni.Read(modlist, path))
            {
                Add(version, section, lines, problems);
            }
            return new FileLines(lines, problems);
        }
    }

    private static void Add(BosVersion version, BosIniSection section, List<BosLine> lines, List<(UnreadReason Problem, RuleSource Source)> problems)
    {
        // only the text between the first two | is read
        var parts = section.Name.Split('|');
        var kind = parts.Length == 1 ? version.KindOf(section.Name) : parts[0] == "Forms" ? BosKind.ConditionalForms : BosKind.ConditionalTransforms;
        foreach (var (source, text) in section.Lines)
        {
            var line = new BosLine(version, source, kind, section.Name, parts.ElementAtOrDefault(1), text);
            if (Problem(line) is { } problem)
            {
                problems.Add((problem, source));
                continue;
            }
            lines.Add(line);
        }
    }

    // why the line is left out; null for one that is kept
    private static UnreadReason? Problem(BosLine line) =>
        line.Fields.Length < 2 ? UnreadReason.Skipped(Strings.NoSecondField)
        : line.Properties.Throws || line.Chance is null ? UnreadReason.Failing(Strings.UnreadableValue)
        : null;
}
