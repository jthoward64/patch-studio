// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>The installed BOS configs as lines, file by file in byte order (Manager.cpp:16-95); forms are looked up later.</summary>
internal sealed class BosConfig
{
    /// <summary>The framework's writer ID, which <see cref="Contract.Edits.FrameworkAction"/>s carry.</summary>
    public const string Framework = "bos";

    private readonly ProblemLog _problems = new();
    private readonly List<BosLine> _lines = [];

    /// <summary>Every line BOS keeps, in file and section order.</summary>
    public IReadOnlyList<BosLine> Lines => _lines;

    public IReadOnlyList<string> Problems => _problems.Lines;

    public IReadOnlySet<string> ProblemFiles => _problems.Files;

    public static BosConfig Read(IModlistContext modlist)
    {
        var config = new BosConfig();
        foreach (var path in BosFiles.List(modlist))
        {
            foreach (var section in BosIni.Read(modlist, path))
            {
                config.Add(path, section);
            }
        }
        return config;
    }

    private void Add(string path, BosIniSection section)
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
                _problems.Add(problem, source.ToString());
                if (problem.EndsWith("left out", StringComparison.Ordinal))
                {
                    continue;
                }
            }
            _lines.Add(line);
        }
    }

    private static string? Problem(BosLine line)
    {
        if (line.Fields.Length < 2)
        {
            return "a line without a second field, which BOS reads past, so it is left out";
        }
        var properties = BosProperties.Parse(line.Properties);
        if (properties.Throws || BosChance.Of(line.Chance) is null)
        {
            return "a value BOS cannot read, which throws out of BOS, and what the game does then is unknown, so the line is left out";
        }
        if (BosChance.Of(line.Chance) < 100)
        {
            return "a chance roll, made per reference in game, so not simulated";
        }
        if (line.Swaps && line.Fields[1].Contains(',', StringComparison.Ordinal))
        {
            return "a pick among several forms, made per reference or session in game, so not simulated";
        }
        return properties.Undecided ? "a value drawn from a range per reference in game, so not simulated" : null;
    }
}
