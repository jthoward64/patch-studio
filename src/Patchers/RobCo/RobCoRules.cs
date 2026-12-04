// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;
using PatchStudio.Patchers.RobCo.Folders;

namespace PatchStudio.Patchers.RobCo;

/// <summary>The installed RobCo Patcher rules of each folder, in the order RobCo applies them.</summary>
internal sealed class RobCoRules
{
    /// <summary>The folders in the order main.cpp:207-315 runs them.</summary>
    public static IReadOnlyList<RobCoFolder> Folders { get; } =
    [
        new Ammo(), new Weapon(), new Race(), new Npc(), new Armor(), new ConstructibleObject(), new ObjectModification(), new Misc(),
        NamedOrAll.Projectile, NamedOrAll.Explosion, new Ingestible(), new FormList(), NamedOrAll.AimModel, new LeveledList(),
    ];

    /// <summary>Its files go under its root, in the folder of the records they patch.</summary>
    public static RuleFilePlaces Places { get; } = new([RobCoFormat.Root], [.. Folders.Select(f => $"{RobCoFormat.Root}/{f.Name}")]);

    /// <summary>One line's filter as its folder reads it; null for a line that is not one rule, or that stops RobCo Patcher.</summary>
    public static RuleFilter? ReadFilter(string folderName, string line, IModlistContext modlist) =>
        Folders.FirstOrDefault(f => f.Name == folderName) is { } folder && new RobCoText(line) is var text && !folder.Aborts(text)
        && folder.Read(new RobCoLineReader(text, modlist)).ToList() is [var rule]
            ? rule.Filter
            : null;

    private readonly ProblemLog _problems = new();

    private RobCoRules(IReadOnlyList<(RobCoFolder Folder, IReadOnlyList<Rule> Rules)> folders) => ByFolder = folders;

    /// <summary>Each switched-on folder with its rules.</summary>
    public IReadOnlyList<(RobCoFolder Folder, IReadOnlyList<Rule> Rules)> ByFolder { get; }

    public IReadOnlyList<string> Problems => _problems.Lines;

    public IReadOnlySet<string> ProblemFiles => _problems.Files;

    public static RobCoRules Read(IModlistContext modlist)
    {
        var settings = IniValues.Open(modlist, RobCoFormat.Settings);
        List<(RobCoFolder, IReadOnlyList<Rule>)> folders = [];
        var rules = new RobCoRules(folders);
        foreach (var folder in Folders.Where(f => RuleFormat.Enabled(settings, f.Switch)))
        {
            List<Rule> read = [];
            folders.Add((folder, read));
            foreach (var path in RobCoFiles.List(modlist, $"{RobCoFormat.Root}/{folder.Name}", folder.GatedByPlugin))
            {
                if (!rules.ReadFile(modlist, folder, path, read))
                {
                    return rules;
                }
            }
        }
        return rules;
    }

    // false when a line throws in RobCo, which ends its run (main.cpp:552-556)
    private bool ReadFile(IModlistContext modlist, RobCoFolder folder, string path, List<Rule> read)
    {
        using var stream = modlist.OpenFile(path)!;
        using var reader = new StreamReader(stream, Encoding.Latin1, detectEncodingFromByteOrderMarks: false);
        // text mode turns CRLF into LF; a lone CR stays in the line
        var lines = reader.ReadToEnd().Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i] is [.., '\r'] ? lines[i][..^1] : lines[i];
            var source = new RuleSource(path, i + 1);
            if (line.Length == 0 || line[0] == '/')
            {
                continue;
            }
            var text = new RobCoText(line);
            if (folder.Aborts(text))
            {
                _problems.Add(Strings.UnreadableNumber, source.ToString());
                return false;
            }
            foreach (var rule in folder.Read(new RobCoLineReader(text, modlist)))
            {
                read.Add(rule with { Source = source });
                foreach (var problem in RuleProblems.Of(rule))
                {
                    _problems.Add(problem, source.ToString());
                }
            }
        }
        return true;
    }
}
