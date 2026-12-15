// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS's tags laid out as its container tabs and taggroups group them, with <see cref="FisOverlay"/> applied.</summary>
internal sealed partial class FisLayout
{
    private static readonly HashSet<string> PairTags = [.. FisOverlay.Pairs.Values.SelectMany(p => p.Tags)];

    private readonly FisConfig _config;
    private readonly HashSet<string> _reached = [with(StringComparer.Ordinal)];

    private FisLayout(FisConfig config) => _config = config;

    /// <summary>A choice of container tab, with a Guess button picking the tab from the record's type, then of taggroup; and for naming rules, tagging by configuration.</summary>
    /// <param name="config">FIS as installed.</param>
    /// <param name="packs">Whether mods ship Complex Sorter rules, which naming rules can be tagged by.</param>
    /// <param name="actions">The Traits of Complex Sorter's actions, each a checkbox under the plugin its category names.</param>
    public static TraitNode Build(FisConfig config, bool packs, IReadOnlyList<ITrait> actions) =>
        packs
            ? new TraitSection(null,
            [
                new FisLayout(config).Root(),
                new TraitCheckboxes(Strings.NodeNamingRule, [FisConfigurationTrait.TraitName]),
                .. actions.GroupBy(a => a.Info.Category).Select(g => new TraitCheckboxes(g.Key, [.. g.Select(a => a.Info.Name)])),
            ])
            : new FisLayout(config).Root();

    private TraitChoice Root()
    {
        var branches = new List<TraitBranch>();
        var byTab = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var tab in _config.Categories.Tabs)
        {
            if (Choice(Strings.NodeGroup, [.. tab.Groups.Select(id => Group(id, [])).OfType<TraitBranch>()], true) is ({ } content, var preset))
            {
                var name = Unique(_config.Names.Text(tab.Name ?? tab.Id), branches);
                byTab[tab.Id] = name;
                branches.Add(new TraitBranch(name, content, Icon(tab.IconTag), preset));
            }
        }
        if (Other() is ({ } other, var otherPreset))
        {
            branches.Add(new TraitBranch(Strings.NodeOther, other, Default: otherPreset));
        }
        var guess = new TraitSidecar(
            Strings.GuessLabel,
            Strings.GuessDescription,
            r => FisGuess.Tab(r, _config.Categories.Tabs) is { } tab ? byTab.GetValueOrDefault(tab.Id) : null);
        return new TraitChoice(Strings.NodeTab, branches, guess);
    }

    // a taggroup as a branch: its generic tag as the default, its other tags, a pair, and its subgroups under it
    private TraitBranch? Group(string id, HashSet<string> seen)
    {
        if (!seen.Add(id) || _config.Categories.Group(id) is not { } group)
        {
            return null;
        }
        var pair = FisOverlay.Pairs.GetValueOrDefault(group.Id);
        var tags = Defined(group.Tags.Where(t => pair is not null ? !pair.Tags.Contains(t) : !PairTags.Contains(t))).ToList();
        var generic = FisOverlay.Generic.TryGetValue(group.Id, out var listed) ? listed.Where(tags.Contains).ToList() : [];
        var rest = tags.Except(generic).ToList();

        // generic tags after the first are subgroups of their own; so are a pair group's tags outside the pair
        var subgroups = generic.Skip(1).Select(t => new TraitBranch(Spaced(t), new TraitSection(null, []), FisIcons.For(t, _config), t)).ToList();
        TraitNode? own;
        if (pair is not null)
        {
            own = new TraitPair(null, pair.FirstName, Options(pair.First), pair.SecondName, Options(pair.Second));
            if (rest.Count > 0)
            {
                subgroups.Add(Tags(Strings.NodeOther, rest));
            }
            if (subgroups.Count > 0)
            {
                subgroups.Insert(0, new TraitBranch(Strings.FormatNodePair(pair.FirstName, pair.SecondName), own));
                own = null;
            }
        }
        else
        {
            own = rest.Count > 0 ? new TraitSelect(Strings.NodeTag, rest) : null;
            if (own is not null && subgroups.Count > 0)
            {
                subgroups.Insert(0, Tags(Strings.NodeSpecific, rest));
                own = null;
            }
        }
        subgroups.AddRange(group.Groups.Select(g => Group(g, seen)).OfType<TraitBranch>());
        var preset = generic.FirstOrDefault() ?? (own is TraitSelect && rest is [var only] ? only : null);
        var (choice, lifted) = Choice(Strings.NodeSubgroup, subgroups, own is null && preset is null);
        preset ??= lifted;
        var content = Content([.. own is null ? [] : new[] { own }, .. choice is null ? Array.Empty<TraitNode>() : [choice]]);
        if (content is null && preset is null)
        {
            return null;
        }
        return new TraitBranch(_config.Names.Text(group.Name ?? id), content ?? new TraitSection(null, []), Icon(group.IconTag), preset);
    }

    // a choice of one branch is just that branch's content; a lone tag's default is handed to the enclosing branch when it may take one
    private static (TraitNode? Content, string? Default) Choice(string name, List<TraitBranch> branches, bool lift)
    {
        if (branches.Count == 0)
        {
            return (null, null);
        }
        if (branches is [var only] && (only.Default is null || (lift && TraitLayouts.Traits(only.Content).All(t => t == only.Default))))
        {
            return (only.Content, only.Default);
        }
        var unique = new List<TraitBranch>();
        foreach (var branch in branches)
        {
            unique.Add(branch with { Name = Unique(branch.Name, unique) });
        }
        return (new TraitChoice(name, unique), null);
    }

    // a lone tag is the branch's default, applied by choosing it
    private static TraitBranch Tags(string name, List<string> tags) => new(name, new TraitSelect(Strings.NodeTag, tags), Default: tags is [var only] ? only : null);

    private static TraitNode? Content(List<TraitNode> parts) => parts switch
    {
        [] => null,
        [var one] => one,
        _ => new TraitSection(null, parts),
    };

    private List<SlotOption> Options(IEnumerable<string> tags) =>
        [.. Defined(tags).Select(t => new SlotOption(FisSlotTrait.NameOf(t, false), FisSlotTrait.NameOf(t, true)))];

    private (TraitNode? Content, string? Default) Other()
    {
        var branches = FisOverlay.Ungrouped
            .Select(u => (u.Name, Tags: Unreached(u.Tags).ToList()))
            .Where(u => u.Tags.Count > 0)
            .Select(u => Tags(u.Name, u.Tags))
            .ToList();
        var listed = FisOverlay.Ungrouped.SelectMany(u => u.Tags).ToHashSet(StringComparer.Ordinal);
        var unlisted = Unreached(_config.Tags.All.Select(t => t.Keyword).Where(t => !listed.Contains(t))).ToList();
        if (unlisted.Count > 0)
        {
            branches.Add(Tags(Strings.NodeUnlisted, unlisted));
        }
        return Choice(Strings.NodeGroup, branches, true);
    }

    private Contract.PreviewIcon? Icon(string? tag) => tag is null ? null : FisIcons.For(tag, _config);

    private IEnumerable<string> Unreached(IEnumerable<string> tags) => tags.Where(t => _config.Tags.Get(t) is not null && !_reached.Contains(t));

    // tags FallUI knows, recorded as reached by the tabs as they are laid out
    private IEnumerable<string> Defined(IEnumerable<string> tags)
    {
        foreach (var tag in tags.Where(t => _config.Tags.Get(t) is not null))
        {
            _reached.Add(tag);
            yield return tag;
        }
    }

    private static string Unique(string name, List<TraitBranch> branches)
    {
        var unique = name;
        for (var i = 2; branches.Any(b => b.Name == unique); i++)
        {
            unique = Punctuation.Qualified(name, i.ToString(CultureInfo.CurrentCulture));
        }
        return unique;
    }

    // "FullArmor" as "Full Armor"
    private static string Spaced(string tag) => Words().Replace(tag, " $1");

    [GeneratedRegex("(?<=[a-z])([A-Z])")]
    private static partial Regex Words();
}
