// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;
using PatchStudio.Patchers.SkyPatcher.Folders;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>The installed SkyPatcher rules of each folder, in the order SkyPatcher applies them.</summary>
internal sealed class SkyPatcherRules
{
    /// <summary>The folders in the order SkyPatcher applies them: <c>raceHook</c> as races load, then main.cpp:1485-1735.</summary>
    public static IReadOnlyList<SkyPatcherFolder> Folders { get; } =
    [
        new RaceHook(), new MagicEffect(), new Ammo(), new Weapon(), new Armor(), new Race(), new Npc(), new Ingestible(), new Ingredient(), new Spell(),
        new Enchantment(), new Projectile(), new Light(), new Outfit(), new Scroll(), new Misc(), new SoulGem(), Listed.Faction, new ConstructibleObject(),
        new Book(), Listed.MovementType, new LeveledList(), new Container(), new FormList(), new Reference(), new Cell(), new Location(), new EncounterZone(),
    ];

    /// <summary>Its files go under its root, in the folder of the records they patch.</summary>
    public static RuleFilePlaces Places { get; } = new([SkyPatcherFormat.Root], [.. Folders.Select(f => $"{SkyPatcherFormat.Root}/{f.Name}")]);

    private readonly ProblemLog _problems = new();

    // the installed files as read, held so a framework opened again while these rules live shares them
    private readonly List<Parsed> _read = [];

    private SkyPatcherRules(IReadOnlyList<(SkyPatcherFolder Folder, IReadOnlyList<Rule> Rules)> folders) => ByFolder = folders;

    /// <summary>Each switched-on folder with its rules.</summary>
    public IReadOnlyList<(SkyPatcherFolder Folder, IReadOnlyList<Rule> Rules)> ByFolder { get; }

    public IReadOnlyList<string> Problems => _problems.Lines;

    public IReadOnlySet<string> ProblemFiles => _problems.Files;

    public static SkyPatcherRules Read(IModlistContext modlist)
    {
        var settings = IniValues.Open(modlist, SkyPatcherFormat.Settings);
        // an item's editor ID exists in game only through po3 Tweaks' GetFormEditorID
        var editorIds = modlist.FileExists(Po3Tweaks.Path);
        List<(SkyPatcherFolder, IReadOnlyList<Rule>)> folders = [];
        var rules = new SkyPatcherRules(folders);
        foreach (var folder in Folders.Where(f => RuleFormat.Enabled(settings, f.Switch, onByDefault: f.OnByDefault)
            && (f.Feature is null || RuleFormat.Enabled(settings, f.Feature, "Features"))))
        {
            List<Rule> read = [];
            folders.Add((folder, read));
            foreach (var path in SkyPatcherFiles.List(modlist, $"{SkyPatcherFormat.Root}/{folder.Name}"))
            {
                rules.ReadFile(modlist, folder, path, editorIds, read);
            }
        }
        return rules;
    }

    /// <summary>One line's filter as its folder reads it; null for a line that is not one rule.</summary>
    public static RuleFilter? ReadFilter(string folderName, string line, IModlistContext modlist) =>
        SkyPatcherText.Parse(line) is { } text && Folders.FirstOrDefault(f => f.Name == folderName) is { } folder
        && folder.Read(new SkyPatcherLineReader(text, modlist, modlist.FileExists(Po3Tweaks.Path))).ToList() is [var rule]
            ? rule.Filter
            : null;

    // an installed file is read once while po3 Tweaks stays as it is
    private void ReadFile(IModlistContext modlist, SkyPatcherFolder folder, string path, bool editorIds, List<Rule> read)
    {
        var file = InstalledReads.Of(modlist, path, "skypatcher file", $"{folder.Name}\n{editorIds}", () => Parse(modlist, folder, path, editorIds));
        _read.Add(file);
        read.AddRange(file.Rules);
        foreach (var (problem, source) in file.Problems)
        {
            _problems.Add(problem, source);
        }
    }

    private sealed record Parsed(IReadOnlyList<Rule> Rules, IReadOnlyList<(string Problem, string Source)> Problems);

    private static Parsed Parse(IModlistContext modlist, SkyPatcherFolder folder, string path, bool editorIds)
    {
        using var stream = modlist.OpenFile(path)!;
        using var reader = new StreamReader(stream, Encoding.Latin1, detectEncodingFromByteOrderMarks: false);
        var lines = reader.ReadToEnd().Split('\n');
        List<Rule> rules = [];
        List<(string, string)> problems = [];
        for (var i = 0; i < lines.Length; i++)
        {
            if (SkyPatcherText.Parse(lines[i]) is not { } text)
            {
                continue;
            }
            var source = new RuleSource(path, i + 1);
            foreach (var rule in folder.Read(new SkyPatcherLineReader(text, modlist, editorIds)))
            {
                rules.Add(rule with { Source = source });
                problems.AddRange(RuleProblems.Of(rule).Select(p => (p, source.ToString())));
            }
        }
        return new Parsed(rules, problems);
    }
}
