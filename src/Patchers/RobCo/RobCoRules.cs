// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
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

    private readonly ProblemLog _problems = new();

    private RobCoRules(IReadOnlyList<(RobCoFolder Folder, IReadOnlyList<Rule> Rules)> folders) => ByFolder = folders;

    /// <summary>Each switched-on folder with its rules.</summary>
    public IReadOnlyList<(RobCoFolder Folder, IReadOnlyList<Rule> Rules)> ByFolder { get; }

    public IReadOnlyList<string> Problems => _problems.Lines;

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
                _problems.Add("a number RobCo Patcher cannot read, which stops it here: no later line or folder applies", source.ToString());
                return false;
            }
            foreach (var rule in folder.Read(new RobCoLineReader(text, modlist)))
            {
                read.Add(rule with { Source = source });
                Report(rule, source);
            }
        }
        return true;
    }

    private void Report(Rule rule, RuleSource source)
    {
        var filters = Unmodelled(rule.Filter).Select(f => f.Key).Distinct(StringComparer.Ordinal).ToList();
        if (filters.Count > 0)
        {
            _problems.Add($"filters this reproduction does not decide, so the line applies to no record here ({string.Join(", ", filters)})", source.ToString());
        }
        var actions = rule.Changes.OfType<FrameworkAction>().Select(a => a.Key).Distinct(StringComparer.Ordinal).ToList();
        if (actions.Count > 0)
        {
            _problems.Add($"actions this reproduction does not apply ({string.Join(", ", actions)})", source.ToString());
        }
    }

    private static IEnumerable<FrameworkFilter> Unmodelled(RuleFilter filter) => filter switch
    {
        FrameworkFilter framework => [framework],
        AllOf all => all.Filters.SelectMany(Unmodelled),
        AnyOf any => any.Filters.SelectMany(Unmodelled),
        Negated negated => Unmodelled(negated.Filter),
        _ => [],
    };
}
